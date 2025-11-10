<script setup lang="ts">
import { ref, watch, nextTick } from "vue";
import {
  fetchPatients,
  createPatient,
  updatePatient,
  deletePatient,
  type Patient,
} from "@/services/patients";
import { useRouter } from "vue-router";

const router = useRouter();

// Mở rộng Patient để có thêm citizenId (CCCD)
type PatientX = Patient & { citizenId?: string };

const rows = ref<PatientX[]>([]);
const total = ref(0);
const page = ref(1);
const pageSize = ref(8);
const q = ref("");
const sort = ref<keyof Patient>("fullName");
const dir = ref<"asc" | "desc">("asc");
const loading = ref(false);
const err = ref("");
const success = ref("");

// lỗi theo từng field (thêm citizenId)
const fieldErrors = ref<
  Partial<Record<keyof Omit<PatientX, "patientId">, string>>
>({});

const showModal = ref(false);
const isEdit = ref(false);
const form = ref<Omit<PatientX, "patientId">>({
  fullName: "",
  dob: "",
  gender: "Nam",
  citizenId: "", // CCCD
});
const editId = ref<number | null>(null);

// debounce search 400ms
let t: any;
watch(q, () => {
  clearTimeout(t);
  t = setTimeout(() => {
    page.value = 1;
    load();
  }, 400);
});

// (tuỳ chọn) đổi trang/kích thước trang thì nạp lại
watch([page, pageSize, sort, dir], load);

function resetMessages() {
  err.value = "";
  success.value = "";
}

function autoClearMessage() {
  setTimeout(() => (success.value = ""), 3000);
}

function validateForm() {
  fieldErrors.value = {};
  if (!form.value.fullName?.trim()) {
    fieldErrors.value.fullName = "Vui lòng nhập họ tên.";
  }
  if (!form.value.dob) {
    fieldErrors.value.dob = "Vui lòng chọn ngày sinh.";
  }
  if (!form.value.gender) {
    fieldErrors.value.gender = "Vui lòng chọn giới tính.";
  }
  // Validate CCCD: bắt buộc 12 chữ số
  const cccd = (form.value.citizenId ?? "").trim();
  if (!cccd) {
    fieldErrors.value.citizenId = "Vui lòng nhập số CCCD.";
  } else if (!/^\d{12}$/.test(cccd)) {
    fieldErrors.value.citizenId = "CCCD phải gồm đúng 12 chữ số.";
  }
  return Object.keys(fieldErrors.value).length === 0;
}

async function load() {
  loading.value = true;
  err.value = "";
  try {
    const res = await fetchPatients({
      q: q.value,
      sort: sort.value,
      dir: dir.value,
      page: page.value,
      pageSize: pageSize.value,
    });
    rows.value = (res.items as PatientX[]) ?? [];
    total.value = res.total ?? rows.value.length ?? 0;
  } catch (e: any) {
    err.value =
      e?.response?.data?.message ||
      e?.response?.data ||
      "Không tải được danh sách bệnh nhân";
  } finally {
    loading.value = false;
  }
}

function openCreate() {
  isEdit.value = false;
  editId.value = null;
  form.value = { fullName: "", dob: "", gender: "Nam", citizenId: "" };
  fieldErrors.value = {};
  resetMessages();
  showModal.value = true;
}

function openEdit(p: PatientX) {
  isEdit.value = true;
  editId.value = p.patientId;
  form.value = {
    fullName: p.fullName,
    dob: p.dob?.slice(0, 10) ?? "",
    gender: p.gender,
    citizenId: p.citizenId ?? "",
  };
  fieldErrors.value = {};
  resetMessages();
  showModal.value = true;
}

async function save() {
  resetMessages();
  if (!validateForm()) {
    err.value = "Vui lòng điền đầy đủ thông tin bắt buộc.";
    await nextTick();
    const el = document.querySelector(".is-invalid") as HTMLElement | null;
    el?.focus();
    return;
  }

  // Check nhanh trùng CCCD trên trang hiện tại
  const cccd = (form.value.citizenId ?? "").trim();
  const dupLocal = rows.value.some(
    (p) =>
      (p.citizenId ?? "") === cccd &&
      (!isEdit.value || p.patientId !== editId.value)
  );
  if (dupLocal) {
    fieldErrors.value.citizenId = "Số CCCD đã tồn tại.";
    err.value = "Trùng CCCD với bệnh nhân khác.";
    await nextTick();
    (document.querySelector(".is-invalid") as HTMLElement | null)?.focus();
    return;
  }

  try {
    if (isEdit.value && editId.value != null) {
      await updatePatient(editId.value, form.value as any);
      success.value = "Cập nhật bệnh nhân thành công.";
    } else {
      await createPatient(form.value as any);
      success.value = "Thêm bệnh nhân thành công.";
    }
    showModal.value = false;
    await load(); // không xoá success
    autoClearMessage();
  } catch (e: any) {
    // Ưu tiên bắt lỗi 409 (duplicate) cho CCCD
    if (e?.response?.status === 409) {
      fieldErrors.value.citizenId = "Số CCCD đã tồn tại.";
      err.value =
        e?.response?.data?.message ||
        "Số CCCD đã tồn tại. Vui lòng kiểm tra lại.";
      await nextTick();
      (document.querySelector(".is-invalid") as HTMLElement | null)?.focus();
      return;
    }
    err.value =
      e?.response?.data?.message || e?.response?.data || "Không lưu được!";
  }
}

async function remove(p: PatientX) {
  resetMessages();
  if (!confirm(`Xóa bệnh nhân ${p.fullName}?`)) return;
  try {
    await deletePatient(p.patientId);
    success.value = "Đã xóa bệnh nhân.";
    await load();
    autoClearMessage();
  } catch (e: any) {
    err.value =
      e?.response?.data?.message || e?.response?.data || "Không xóa được!";
  }
}

// click Enter trong ô tìm kiếm → tìm ngay (bỏ debounce)
function searchNow() {
  clearTimeout(t);
  page.value = 1;
  load();
}

function clearSearch() {
  if (!q.value) return;
  q.value = "";
  searchNow();
}

load();
</script>

<template>
  <div class="container py-4">
    <div
      class="d-flex flex-wrap gap-2 justify-content-between align-items-center mb-3"
    >
      <h2 class="m-0">🧑‍⚕️ Quản lý bệnh nhân</h2>

      <!-- Thanh tìm kiếm -->
      <div class="input-group" style="max-width: 520px">
        <span class="input-group-text">🔎</span>
        <input
          type="text"
          v-model="q"
          class="form-control"
          placeholder="Tìm theo họ tên / CCCD / SĐT..."
          @keyup.enter="searchNow"
          aria-label="Tìm kiếm bệnh nhân"
        />
        <button
          class="btn btn-outline-secondary"
          type="button"
          @click="clearSearch"
        >
          Xóa
        </button>
      </div>

      <button class="btn btn-primary btn-sm" @click="openCreate">
        + Thêm bệnh nhân
      </button>
    </div>

    <!-- Thông báo -->
    <div
      v-if="success"
      class="alert alert-success alert-dismissible fade show"
      role="alert"
    >
      {{ success }}
      <button type="button" class="btn-close" @click="success = ''"></button>
    </div>
    <div
      v-if="err"
      class="alert alert-danger alert-dismissible fade show"
      role="alert"
    >
      {{ err }}
      <button type="button" class="btn-close" @click="err = ''"></button>
    </div>

    <div class="card">
      <div class="card-body p-0">
        <table class="table table-striped mb-0">
          <thead class="table-light">
            <tr>
              <th style="width: 72px">#</th>
              <th>Họ tên</th>
              <th>CCCD</th>
              <th>Ngày sinh</th>
              <th>Giới tính</th>
              <th class="text-end">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(p, i) in rows" :key="p.patientId">
              <td>{{ (page - 1) * pageSize + i + 1 }}</td>
              <td>
                <a
                  href=""
                  @click.prevent="router.push(`/benh-nhan/${p.patientId}`)"
                >
                  {{ p.fullName }}
                </a>
              </td>
              <td>{{ p.citizenId || "-" }}</td>
              <td>{{ p.dob?.slice(0, 10) }}</td>
              <td>{{ p.gender }}</td>
              <td class="text-end">
                <button
                  class="btn btn-sm btn-outline-secondary me-1"
                  @click="openEdit(p)"
                >
                  Sửa
                </button>
                <button
                  class="btn btn-sm btn-outline-danger"
                  @click="remove(p)"
                >
                  Xóa
                </button>
              </td>
            </tr>
            <tr v-if="!loading && rows.length === 0">
              <td colspan="6" class="text-center py-3">Chưa có bệnh nhân</td>
            </tr>
            <tr v-if="loading">
              <td colspan="6" class="text-center py-3">⏳ Đang tải...</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- (tuỳ chọn) Hiển thị tổng -->
      <div class="card-footer text-muted small">Tổng: {{ total }} bản ghi</div>
    </div>

    <!-- Modal -->
    <div
      v-if="showModal"
      class="modal fade show d-block"
      style="background: rgba(0, 0, 0, 0.5)"
    >
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">{{ isEdit ? "Sửa" : "Thêm" }} bệnh nhân</h5>
            <button
              type="button"
              class="btn-close"
              @click="showModal = false"
            ></button>
          </div>
          <div class="modal-body">
            <div class="mb-3">
              <label class="form-label">Họ tên</label>
              <input
                type="text"
                v-model="form.fullName"
                required
                :class="[
                  'form-control',
                  { 'is-invalid': fieldErrors.fullName },
                ]"
              />
              <div v-if="fieldErrors.fullName" class="invalid-feedback">
                {{ fieldErrors.fullName }}
              </div>
            </div>

            <div class="mb-3">
              <label class="form-label">CCCD</label>
              <input
                type="text"
                v-model="form.citizenId"
                inputmode="numeric"
                maxlength="12"
                placeholder="12 chữ số"
                required
                :class="[
                  'form-control',
                  { 'is-invalid': fieldErrors.citizenId },
                ]"
              />
              <div v-if="fieldErrors.citizenId" class="invalid-feedback">
                {{ fieldErrors.citizenId }}
              </div>
            </div>

            <div class="mb-3">
              <label class="form-label">Ngày sinh</label>
              <input
                type="date"
                v-model="form.dob"
                required
                :class="['form-control', { 'is-invalid': fieldErrors.dob }]"
              />
              <div v-if="fieldErrors.dob" class="invalid-feedback">
                {{ fieldErrors.dob }}
              </div>
            </div>

            <div class="mb-3">
              <label class="form-label">Giới tính</label>
              <select
                v-model="form.gender"
                required
                :class="['form-select', { 'is-invalid': fieldErrors.gender }]"
              >
                <option value="Nam">Nam</option>
                <option value="Nữ">Nữ</option>
              </select>
              <div v-if="fieldErrors.gender" class="invalid-feedback">
                {{ fieldErrors.gender }}
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button
              type="button"
              class="btn btn-secondary"
              @click="showModal = false"
            >
              Đóng
            </button>
            <button type="button" class="btn btn-primary" @click="save">
              Lưu
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
