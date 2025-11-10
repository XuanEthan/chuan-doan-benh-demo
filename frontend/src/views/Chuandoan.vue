<script setup lang="ts">
import { ref, onMounted } from "vue";
import {
  getSymptomList,
  runDiagnosis,
  saveDiagnosis,
} from "@/services/diagnosis";
import { fetchPatients, type Patient } from "@/services/patients";

const availableSymptoms = ref<string[]>([]);
const selectedSymptoms = ref<string[]>([]);
const selectedAvailable = ref<string[]>([]);
const selectedChosen = ref<string[]>([]);
const diagnosisResults = ref<any[]>([]);

const patients = ref<Patient[]>([]);
const selectedPatient = ref<Patient | null>(null);

/* ====== State phần KẾT LUẬN + lỗi ====== */
const form = ref({
  symptoms: "",
  diseases: "",
  medicinesAdvice: "",
  doctorAdvice: "",
  diagnoseDate: new Date().toISOString().slice(0, 10), // yyyy-MM-dd
});
const saving = ref(false);
const conclusionErrors = ref<string[]>([]);

onMounted(async () => {
  try {
    availableSymptoms.value = ["Đang tải danh sách triệu chứng..."];
    availableSymptoms.value = await getSymptomList();
  } catch (err) {
    console.log(err);
    availableSymptoms.value = [];
  }

  try {
    const res = await fetchPatients({ page: 1, pageSize: 100 });
    patients.value = res.items;
  } catch (err) {
    console.error("Không tải được danh sách bệnh nhân", err);
  }
});

function addSymptoms() {
  selectedSymptoms.value.push(...selectedAvailable.value);
  availableSymptoms.value = availableSymptoms.value.filter(
    (s) => !selectedAvailable.value.includes(s)
  );
  selectedAvailable.value = [];
}

function removeSymptoms() {
  availableSymptoms.value.push(...selectedChosen.value);
  selectedSymptoms.value = selectedSymptoms.value.filter(
    (s) => !selectedChosen.value.includes(s)
  );
  selectedChosen.value = [];
}

async function diagnose() {
  try {
    diagnosisResults.value = await runDiagnosis(selectedSymptoms.value);

    // Gợi ý tự động nếu form đang trống
    if (!form.value.diseases && diagnosisResults.value?.length) {
      const top = diagnosisResults.value.slice(0, 2).map((x: any) => x.name);
      form.value.diseases = top.join(", ");
    }
    if (!form.value.symptoms && selectedSymptoms.value.length) {
      form.value.symptoms = selectedSymptoms.value.join(", ");
    }
  } catch (err) {
    console.error(err);
  }
}

/* ====== Validate phần KẾT LUẬN ====== */
function validateConclusion(): boolean {
  const errs: string[] = [];

  if (!selectedPatient.value) errs.push("Vui lòng chọn bệnh nhân.");

  // Kiểm tra ngày hợp lệ
  const d = new Date(form.value.diagnoseDate);
  if (!(form.value.diagnoseDate && !isNaN(d.getTime()))) {
    errs.push("Ngày chẩn đoán không hợp lệ.");
  }

  // Tự điền nếu trống, nếu vẫn trống thì báo lỗi
  if (!form.value.symptoms) {
    if (selectedSymptoms.value.length) {
      form.value.symptoms = selectedSymptoms.value.join(", ");
    } else {
      errs.push("Vui lòng nhập/ chọn triệu chứng của bệnh nhân.");
    }
  }

  if (!form.value.diseases) {
    if (diagnosisResults.value?.length) {
      const top = diagnosisResults.value.slice(0, 2).map((x: any) => x.name);
      form.value.diseases = top.join(", ");
    } else {
      errs.push("Vui lòng nhập/ chọn bệnh chẩn đoán.");
    }
  }

  // Giới hạn độ dài các trường để tránh payload quá lớn
  const lim = (s: string, n: number) => (s?.length > n ? s.slice(0, n) : s);
  form.value.symptoms = lim(form.value.symptoms, 1000);
  form.value.diseases = lim(form.value.diseases, 500);
  form.value.medicinesAdvice = lim(form.value.medicinesAdvice, 500);
  form.value.doctorAdvice = lim(form.value.doctorAdvice, 2000);

  conclusionErrors.value = errs;
  return errs.length === 0;
}

async function saveResults() {
  if (!validateConclusion()) return;

  saving.value = true;
  try {
    const payload = {
      patientId: selectedPatient.value!.patientId,
      Symptoms: form.value.symptoms,
      Diseases: form.value.diseases,
      medicinesAdvice: form.value.medicinesAdvice,
      doctorAdvice: form.value.doctorAdvice,
      diagnoseDate: form.value.diagnoseDate, // yyyy-MM-dd
      doctorName: "", // backend tự gán
    };

    const res = await saveDiagnosis(payload);
    if (res.status === 200 || res.status === 204) {
      alert("Kết quả đã được lưu thành công!");
      // (tuỳ chọn) reset 1 phần:
      // form.value.doctorAdvice = "";
      // form.value.medicinesAdvice = "";
    } else {
      throw new Error(`Lưu thất bại (status ${res.status})`);
    }
  } catch (error: any) {
    console.error("Error saving results:", error);
    const msg =
      error?.response?.data ??
      error?.message ??
      "Đã xảy ra lỗi khi lưu kết quả.";
    alert(msg);
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <div class="container py-4">
    <!-- Thông tin bệnh nhân -->
    <div class="card mb-4">
      <div class="card-header fw-bold">Thông tin bệnh nhân</div>
      <div class="card-body">
        <div class="mb-3">
          <label for="patientSelect" class="form-label">Chọn bệnh nhân</label>
          <select
            id="patientSelect"
            class="form-select"
            v-model="selectedPatient"
          >
            <option disabled value="">-- Chọn bệnh nhân --</option>
            <option v-for="p in patients" :key="p.patientId" :value="p">
              {{ p.patientId }} - {{ p.fullName }} - {{ p.gender }}
            </option>
          </select>
        </div>
        <div v-if="selectedPatient" class="alert alert-secondary">
          <p><b>Họ tên:</b> {{ selectedPatient.fullName }}</p>
          <p><b>Giới tính:</b> {{ selectedPatient.gender }}</p>
          <p><b>Ngày sinh:</b> {{ selectedPatient.dob }}</p>
        </div>
      </div>
    </div>

    <!-- Chọn triệu chứng -->
    <div class="card mb-4">
      <div class="card-header fw-bold">Chọn triệu chứng</div>
      <div class="card-body row">
        <div class="col-md-5">
          <label class="form-label">Danh sách triệu chứng</label>
          <select
            class="form-select"
            size="10"
            multiple
            v-model="selectedAvailable"
          >
            <option v-for="s in availableSymptoms" :key="s" :value="s">
              {{ s }}
            </option>
          </select>
        </div>
        <div
          class="col-md-2 d-flex flex-column justify-content-center align-items-center gap-2"
        >
          <button
            class="btn btn-outline-primary"
            type="button"
            @click="addSymptoms"
          >
            &gt;&gt;
          </button>
          <button
            class="btn btn-outline-danger"
            type="button"
            @click="removeSymptoms"
          >
            &lt;&lt;
          </button>
        </div>
        <div class="col-md-5">
          <label class="form-label">Triệu chứng đã chọn</label>
          <select
            class="form-select"
            size="10"
            multiple
            v-model="selectedChosen"
          >
            <option v-for="s in selectedSymptoms" :key="s" :value="s">
              {{ s }}
            </option>
          </select>
        </div>
      </div>
    </div>

    <!-- Action buttons -->
    <div class="mb-4 text-end">
      <button class="btn btn-success me-2" type="button" @click="diagnose">
        Chuẩn đoán
      </button>
    </div>

    <!-- Kết quả + Kết luận -->
    <div class="row">
      <div class="col-lg-7 mb-4">
        <div class="card h-100">
          <div class="card-header fw-bold">Kết quả chẩn đoán đề nghị</div>
          <div class="card-body p-0">
            <table class="table table-striped mb-0">
              <thead class="table-light">
                <tr>
                  <th>Tên bệnh</th>
                  <th>Xác suất</th>
                  <th>Triệu chứng khớp</th>
                  <th>Triệu chứng không khớp</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="item in diagnosisResults" :key="item.name">
                  <td>{{ item.name }}</td>
                  <td>{{ (item.score * 100).toFixed(2) }}%</td>
                  <td>{{ item.matchedSymptoms.join(", ") }}</td>
                  <td>{{ item.unmatchedSymptoms.join(", ") }}</td>
                </tr>
                <tr v-if="!diagnosisResults.length">
                  <td colspan="4" class="text-center py-3">Chưa có kết quả</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- KẾT LUẬN -->
      <div class="col-lg-5 mb-4">
        <div class="card h-100">
          <div
            class="card-header fw-bold d-flex justify-content-between align-items-center"
          >
            <span>Kết luận</span>
            <small class="text-muted" v-if="saving">Đang lưu…</small>
          </div>
          <div class="card-body">
            <!-- Hiện lỗi -->
            <div v-if="conclusionErrors.length" class="alert alert-warning">
              <div class="fw-bold mb-1">Vui lòng xử lý các lỗi sau:</div>
              <ul class="mb-0">
                <li v-for="e in conclusionErrors" :key="e">{{ e }}</li>
              </ul>
            </div>

            <div class="mb-3">
              <label class="form-label">Bệnh nhân có triệu chứng</label>
              <input type="text" class="form-control" v-model="form.symptoms" />
              <div class="form-text">
                Gợi ý: bấm “Chuẩn đoán” rồi lấy nhanh từ Triệu chứng đã chọn.
              </div>
            </div>

            <div class="mb-3">
              <label class="form-label">Bệnh nhân bị mắc bệnh</label>
              <input type="text" class="form-control" v-model="form.diseases" />
              <div class="form-text">
                Sẽ tự gợi ý từ kết quả AI (top 1–2) nếu để trống.
              </div>
            </div>

            <div class="mb-3">
              <label class="form-label">Thuốc điều trị đề xuất</label>
              <input
                type="text"
                class="form-control"
                v-model="form.medicinesAdvice"
              />
            </div>

            <div class="mb-3">
              <label class="form-label">Chú thích</label>
              <textarea
                class="form-control"
                rows="3"
                v-model="form.doctorAdvice"
              ></textarea>
            </div>

            <div class="mb-3">
              <label class="form-label">Ngày chẩn đoán</label>
              <input
                type="date"
                class="form-control"
                v-model="form.diagnoseDate"
              />
            </div>

            <div class="mb-3">
              <label class="form-label">Người thực hiện chẩn đoán</label>
              <input
                type="text"
                class="form-control"
                disabled
                value="(lấy từ tài khoản bác sĩ)"
              />
            </div>

            <div class="text-end">
              <button
                class="btn btn-primary"
                type="button"
                :disabled="saving"
                @click="saveResults"
              >
                {{ saving ? "Đang lưu..." : "Lưu kết quả" }}
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
