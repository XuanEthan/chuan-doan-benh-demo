<script setup lang="ts">
import { ref, onMounted } from "vue";
import { http } from "@/lib/http";
import dayjs from "dayjs";

type Counts = {
  totalPatients: number;
  totalDoctors: number;
  diagnosesThisMonth: number;
};

const counts = ref<Counts>({
  totalPatients: 0,
  totalDoctors: 0,
  diagnosesThisMonth: 0,
});

// 30 ngày gần nhất (dùng cho bảng)
const from = ref(dayjs().add(-29, "day").format("YYYY-MM-DD"));
const to = ref(dayjs().format("YYYY-MM-DD"));
const byDate = ref<{ date: string; count: number }[]>([]);
const loading = ref(false);

// YYYY-MM-DD -> ISO UTC đầu ngày
function toUtcIsoStartOfDay(d: string) {
  return `${d}T00:00:00Z`;
}

// Tháng hiện tại (UTC, trả ISO) — KHÔNG cần dayjs.utc()
function getCurrentMonthRangeIsoUtc() {
  const now = new Date();
  const y = now.getUTCFullYear();
  const m = now.getUTCMonth();
  const start = new Date(Date.UTC(y, m, 1, 0, 0, 0)).toISOString();
  const end = new Date(Date.UTC(y, m + 1, 1, 0, 0, 0)).toISOString(); // exclusive
  return { start, end };
}

async function fetchDiagnosesThisMonth(): Promise<number> {
  const { start, end } = getCurrentMonthRangeIsoUtc();
  const { data } = await http.get<Array<{ date: string; count: number }>>(
    "/api/Reports/diagnoses-by-date",
    { params: { from: start, to: end } }
  );
  if (!Array.isArray(data)) return 0;
  return data.reduce((sum, x) => sum + Number(x?.count ?? 0), 0);
}

async function loadCounts() {
  try {
    const r = await http.get("/api/Reports/overview");
    const ov = r.data || {};
    counts.value = {
      totalPatients: Number(ov.totalPatients ?? ov.patients ?? 0),
      totalDoctors: Number(ov.totalDoctors ?? ov.doctors ?? 0),
      diagnosesThisMonth: Number(ov.diagnosesThisMonth ?? 0),
    };
    return;
  } catch {
    // fallback
  }

  const [cRes, monthTotal] = await Promise.all([
    http.get("/api/Reports/counts"),
    fetchDiagnosesThisMonth(),
  ]);
  const c = cRes.data || {};
  counts.value = {
    totalPatients: Number(c.patients ?? 0),
    totalDoctors: Number(c.doctors ?? 0),
    diagnosesThisMonth: monthTotal,
  };
}

async function loadByDate() {
  const params = {
    from: toUtcIsoStartOfDay(from.value),
    to: toUtcIsoStartOfDay(to.value),
  };
  const r = await http.get("/api/Reports/diagnoses-by-date", { params });
  byDate.value = Array.isArray(r.data) ? r.data : [];
}

async function reload() {
  loading.value = true;
  try {
    await Promise.all([loadCounts(), loadByDate()]);
  } finally {
    loading.value = false;
  }
}

onMounted(reload);
</script>

<template>
  <div>
    <h2 class="fw-bold mb-3">📊 Thống kê & báo cáo</h2>

    <div class="row g-3 mb-4">
      <div class="col-md-4">
        <div class="card shadow-sm">
          <div class="card-body">
            <div class="text-muted">Tổng bệnh nhân</div>
            <div class="fs-3 fw-bold">{{ counts.totalPatients }}</div>
          </div>
        </div>
      </div>
      <div class="col-md-4">
        <div class="card shadow-sm">
          <div class="card-body">
            <div class="text-muted">Tổng bác sĩ</div>
            <div class="fs-3 fw-bold">{{ counts.totalDoctors }}</div>
          </div>
        </div>
      </div>
      <div class="col-md-4">
        <div class="card shadow-sm">
          <div class="card-body">
            <div class="text-muted">Ca chẩn đoán (tháng này)</div>
            <div class="fs-3 fw-bold">{{ counts.diagnosesThisMonth }}</div>
          </div>
        </div>
      </div>
    </div>

    <div class="card shadow-sm">
      <div class="card-header d-flex align-items-center gap-2">
        <b>Biểu bảng số ca chẩn đoán theo ngày</b>
        <input
          type="date"
          v-model="from"
          class="form-control form-control-sm ms-auto"
          style="max-width: 160px"
        />
        <span>→</span>
        <input
          type="date"
          v-model="to"
          class="form-control form-control-sm"
          style="max-width: 160px"
        />
        <button class="btn btn-sm btn-outline-secondary ms-2" @click="reload">
          Lọc
        </button>
      </div>
      <div class="card-body p-0">
        <table class="table table-striped mb-0">
          <thead class="table-light">
            <tr>
              <th>Ngày</th>
              <th class="text-end">Số ca</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="loading">
              <td colspan="2" class="text-center py-3">Đang tải…</td>
            </tr>
            <tr v-for="r in byDate" :key="r.date">
              <td>{{ r.date }}</td>
              <td class="text-end">{{ r.count }}</td>
            </tr>
            <tr v-if="!loading && byDate.length === 0">
              <td colspan="2" class="text-center py-3">Không có dữ liệu</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>
