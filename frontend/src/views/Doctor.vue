<script setup lang="ts">
import { ref, reactive, onMounted, computed, nextTick, watch } from "vue";
import { http } from "@/lib/http";
import { useAuth } from "@/stores/auth";

// ========== Types ==========
type Doctor = {
  doctorId: number;
  fullName: string;
  email: string;
  phone?: string;
  specialty?: string;
  password?: string; // dùng khi thêm mới
};

// ========== State ==========
const auth = useAuth();
const rows = ref<Doctor[]>([]);
const total = ref(0);
const page = ref(1);
const pageSize = ref(10);
const q = ref("");
const sort = ref<"fullName" | "email" | "phone" | "specialty">("fullName");
const dir = ref<"asc" | "desc">("asc");
const loading = ref(false);
const saving = ref(false);

// thông báo
const err = ref("");
const success = ref("");
const fieldErrors = ref<
  Partial<Record<"fullName" | "email" | "password", string>>
>({});

const showModal = ref(false);
const editingId = ref<number | null>(null);
const form = reactive<Doctor>({
  doctorId: 0,
  fullName: "",
  email: "",
  phone: "",
  specialty: "",
  password: "",
});

const canAdmin = computed(() => auth.user?.role === "ADMIN");

// ========== Helpers ==========
function resetMessages() {
  err.value = "";
  success.value = "";
}
function autoClearSuccess() {
  setTimeout(() => (success.value = ""), 3000);
}
function getErrorMessage(e: any) {
  return (
    e?.response?.data?.message ||
    e?.response?.data?.error ||
    (typeof e?.response?.data === "string" ? e.response.data : "") ||
    e?.message ||
    "Có lỗi xảy ra. Vui lòng thử lại."
  );
}
function validateForm() {
  fieldErrors.value = {};
  if (!form.fullName?.trim()) {
    fieldErrors.value.fullName = "Vui lòng nhập họ tên.";
  }
  const email = form.email?.trim() || "";
  const emailOk = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
  if (!email) fieldErrors.value.email = "Vui lòng nhập email.";
  else if (!emailOk) fieldErrors.value.email = "Email không hợp lệ.";

  // chỉ bắt buộc mật khẩu khi thêm mới
  if (!editingId.value) {
    const pwd = form.password?.trim() || "";
    if (!pwd) fieldErrors.value.password = "Vui lòng nhập mật khẩu.";
    else if (pwd.length < 6)
      fieldErrors.value.password = "Mật khẩu tối thiểu 6 ký tự.";
  }

  const ok = Object.keys(fieldErrors.value).length === 0;
  if (!ok)
    nextTick(() =>
      (document.querySelector(".is-invalid") as HTMLElement | null)?.focus()
    );
  return ok;
}

// ========== Load (chống đua request) ==========
let reqSeq = 0; // tăng dần, chỉ chấp nhận kết quả mới nhất

async function load(opts: { keepMessages?: boolean } = {}) {
  loading.value = true;
  if (!opts.keepMessages) err.value = "";

  const mySeq = ++reqSeq;

  // chuẩn hoá tham số
  const keyword = q.value.trim();
  const sendQ = keyword.length ? keyword : undefined;

  // chốt sort/dir an toàn
  const sortSafe = (
    ["fullName", "email", "phone", "specialty"] as const
  ).includes(sort.value)
    ? sort.value
    : "fullName";
  const dirSafe = dir.value === "desc" ? "desc" : "asc";

  try {
    const res = await http.get("/api/Doctors", {
      params: {
        // hỗ trợ cả 2 tên tham số để tương thích backend
        q: sendQ,
        search: sendQ,
        sort: sortSafe,
        dir: dirSafe,
        page: page.value,
        pageSize: pageSize.value,
      },
    });

    // nếu có request mới hơn hoàn tất trước, bỏ qua kết quả cũ
    if (mySeq !== reqSeq) return;

    const data = res.data;
    if (Array.isArray(data)) {
      rows.value = data;
      total.value = data.length;
    } else {
      // chấp nhận nhiều schema trả về
      rows.value = data.items ?? data.Items ?? [];
      total.value = data.total ?? data.Total ?? data.count ?? rows.value.length;
      // nếu backend có trả page/pageSize, đồng bộ (không bắt buộc)
      if (typeof data.page === "number") page.value = data.page;
      if (typeof data.pageSize === "number") pageSize.value = data.pageSize;
    }
  } catch (e: any) {
    if (mySeq !== reqSeq) return; // bỏ lỗi của request cũ
    err.value = getErrorMessage(e) || "Không tải được danh sách bác sĩ.";
  } finally {
    if (mySeq === reqSeq) loading.value = false;
  }
}

// ========== Sort / Search / Paging ==========
function setSort(s: typeof sort.value) {
  if (sort.value === s) dir.value = dir.value === "asc" ? "desc" : "asc";
  else {
    sort.value = s;
    dir.value = "asc";
  }
  page.value = 1;
  load();
}

// Debounce tìm kiếm khi gõ (350ms)
let debounceTimer: number | undefined;
watch(q, () => {
  window.clearTimeout(debounceTimer);
  debounceTimer = window.setTimeout(() => {
    page.value = 1;
    load();
  }, 350);
});

// Nếu đổi pageSize (nếu bạn thêm select), đưa về trang 1
watch(pageSize, () => {
  page.value = 1;
  load();
});

// ========== CRUD ==========
function openNew() {
  editingId.value = null;
  Object.assign(form, {
    doctorId: 0,
    fullName: "",
    email: "",
    phone: "",
    specialty: "",
    password: "",
  });
  fieldErrors.value = {};
  resetMessages();
  showModal.value = true;
}

function openEdit(row: Doctor) {
  editingId.value = row.doctorId;
  Object.assign(form, row);
  form.password = ""; // reset khi sửa
  fieldErrors.value = {};
  resetMessages();
  showModal.value = true;
}

async function save() {
  resetMessages();
  if (!canAdmin.value) {
    err.value = "Bạn không có quyền thực hiện thao tác này.";
    return;
  }
  if (!validateForm()) {
    err.value = "Vui lòng điền đầy đủ thông tin bắt buộc.";
    return;
  }
  saving.value = true;
  try {
    if (editingId.value) {
      // cập nhật bác sĩ
      await http.put(`/api/Doctors/${editingId.value}`, {
        fullName: form.fullName?.trim(),
        email: form.email?.trim(),
        phone: form.phone?.trim(),
        specialty: form.specialty?.trim(),
      });
      showModal.value = false;
      await load({ keepMessages: true }); // giữ message
      success.value = "Cập nhật bác sĩ thành công."; // đặt SAU khi load
    } else {
      // thêm mới bác sĩ + user (đúng endpoint)
      await http.post("/api/Auth/register-doctor", {
        fullName: form.fullName?.trim(),
        email: form.email?.trim(),
        phone: form.phone?.trim(),
        specialty: form.specialty?.trim(),
        password: form.password?.trim(),
      });
      showModal.value = false;
      await load({ keepMessages: true }); // giữ message
      success.value = "Thêm bác sĩ thành công."; // đặt SAU khi load
    }
    autoClearSuccess();
  } catch (e: any) {
    const s = e?.response?.status;
    err.value =
      s === 401 || s === 403
        ? "Phiên đăng nhập đã hết hạn hoặc bạn không có quyền."
        : getErrorMessage(e) || "Không lưu được dữ liệu.";
  } finally {
    saving.value = false;
  }
}

async function remove(id: number) {
  resetMessages();
  if (!canAdmin.value) {
    err.value = "Bạn không có quyền thực hiện thao tác này.";
    return;
  }
  if (!confirm("Xóa bác sĩ này?")) return;
  try {
    await http.delete(`/api/Doctors/${id}`);
    await load({ keepMessages: true });
    success.value = "Đã xóa bác sĩ.";
    autoClearSuccess();
  } catch (e: any) {
    err.value = getErrorMessage(e) || "Không xóa được.";
  }
}

onMounted(() => load());
</script>

<template>
  <div>
    <h2 class="fw-bold mb-3">👨‍⚕️ Quản lý bác sĩ</h2>

    <div v-if="!canAdmin" class="alert alert-warning">
      Bạn không có quyền truy cập trang này.
    </div>

    <!-- Alerts -->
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

    <div class="d-flex gap-2 align-items-center mb-3">
      <input
        v-model="q"
        @keyup.enter="(page = 1), load()"
        class="form-control"
        placeholder="Tìm theo tên, email, số ĐT, chuyên khoa"
        aria-label="Tìm kiếm bác sĩ"
      />
      <button class="btn btn-outline-secondary" @click="(page = 1), load()">
        Tìm
      </button>
      <button
        class="btn btn-primary ms-auto"
        :disabled="!canAdmin"
        @click="openNew"
      >
        ➕ Thêm bác sĩ
      </button>
    </div>

    <div class="table-responsive">
      <table class="table table-hover align-middle">
        <thead class="table-light">
          <tr>
            <th style="width: 60px">#</th>
            <th role="button" @click="setSort('fullName')">Họ tên</th>
            <th role="button" @click="setSort('email')">Email</th>
            <th role="button" @click="setSort('phone')">SĐT</th>
            <th role="button" @click="setSort('specialty')">Chuyên khoa</th>
            <th class="text-end" style="width: 160px">Hành động</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="loading">
            <td colspan="6" class="text-center">Đang tải…</td>
          </tr>
          <tr v-for="(r, i) in rows" :key="r.doctorId">
            <td>{{ (page - 1) * pageSize + i + 1 }}</td>
            <td>{{ r.fullName }}</td>
            <td>{{ r.email }}</td>
            <td>{{ r.phone || "-" }}</td>
            <td>{{ r.specialty || "-" }}</td>
            <td class="text-end">
              <button
                class="btn btn-sm btn-outline-info me-1"
                :disabled="!canAdmin"
                @click="openEdit(r)"
              >
                Sửa
              </button>
              <button
                class="btn btn-sm btn-outline-danger"
                :disabled="!canAdmin"
                @click="remove(r.doctorId)"
              >
                Xóa
              </button>
            </td>
          </tr>
          <tr v-if="!loading && rows.length === 0">
            <td colspan="6" class="text-center">Không có dữ liệu</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="d-flex align-items-center gap-2">
      <span class="text-muted">Tổng: {{ total }}</span>
      <div class="ms-auto d-flex gap-2">
        <button
          class="btn btn-sm btn-outline-secondary"
          :disabled="page === 1"
          @click="page--, load()"
        >
          «
        </button>
        <span class="px-2">Trang {{ page }}</span>
        <button
          class="btn btn-sm btn-outline-secondary"
          :disabled="page * pageSize >= total"
          @click="page++, load()"
        >
          »
        </button>
      </div>
    </div>

    <!-- Modal -->
    <div
      class="modal fade show"
      tabindex="-1"
      style="display: block"
      v-if="showModal"
    >
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">
              {{ editingId ? "Sửa bác sĩ" : "Thêm bác sĩ" }}
            </h5>
            <button class="btn-close" @click="showModal = false"></button>
          </div>

          <div class="modal-body">
            <div class="mb-2">
              <label class="form-label">Họ tên</label>
              <input
                v-model="form.fullName"
                class="form-control"
                :class="{ 'is-invalid': fieldErrors.fullName }"
                required
              />
              <div v-if="fieldErrors.fullName" class="invalid-feedback">
                {{ fieldErrors.fullName }}
              </div>
            </div>
            <div class="mb-2">
              <label class="form-label">Email</label>
              <input
                v-model="form.email"
                class="form-control"
                type="email"
                :class="{ 'is-invalid': fieldErrors.email }"
                required
              />
              <div v-if="fieldErrors.email" class="invalid-feedback">
                {{ fieldErrors.email }}
              </div>
            </div>
            <div class="mb-2">
              <label class="form-label">SĐT</label>
              <input v-model="form.phone" class="form-control" />
            </div>
            <div class="mb-2">
              <label class="form-label">Chuyên khoa</label>
              <input v-model="form.specialty" class="form-control" />
            </div>
            <div class="mb-2" v-if="!editingId">
              <label class="form-label">Mật khẩu</label>
              <input
                v-model="form.password"
                class="form-control"
                type="password"
                :class="{ 'is-invalid': fieldErrors.password }"
                required
              />
              <div v-if="fieldErrors.password" class="invalid-feedback">
                {{ fieldErrors.password }}
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button
              class="btn btn-light"
              :disabled="saving"
              @click="showModal = false"
            >
              Hủy
            </button>
            <button class="btn btn-primary" :disabled="saving" @click="save">
              <span v-if="saving">Đang lưu…</span>
              <span v-else>Lưu</span>
            </button>
          </div>
        </div>
      </div>
    </div>
    <div v-if="showModal" class="modal-backdrop fade show"></div>
  </div>
</template>
