// src/services/report.ts
import { http } from "@/lib/http";

/** Shape FE mong đợi ở Dashboard */
export interface Overview {
  totalPatients: number;
  totalDoctors: number;
  diagnosesThisMonth: number;
  topDiseases: { name: string; count: number }[];
}

/** Tính mốc UTC đầu tháng và đầu tháng kế tiếp (khớp backend dùng UTC) */
function getUtcMonthRange(d: Date = new Date()) {
  const y = d.getUTCFullYear();
  const m = d.getUTCMonth(); // 0..11
  const from = new Date(Date.UTC(y, m, 1, 0, 0, 0));
  const to = new Date(Date.UTC(y, m + 1, 1, 0, 0, 0)); // exclusive
  return { from, to };
}

/** Gọi /api/Reports/counts */
async function fetchCounts(): Promise<{
  patients: number;
  doctors: number;
  diagnoses: number;
}> {
  const { data } = await http.get("/api/Reports/counts");
  return {
    patients: Number(data?.patients ?? 0),
    doctors: Number(data?.doctors ?? 0),
    diagnoses: Number(data?.diagnoses ?? 0),
  };
}

/** Gọi /api/Reports/diagnoses-by-date và cộng dồn */
async function fetchDiagnosesThisMonth(): Promise<number> {
  const { from, to } = getUtcMonthRange(new Date());
  const params = {
    from: from.toISOString(),
    to: to.toISOString(),
  };
  const { data } = await http.get<Array<{ date: string; count: number }>>(
    "/api/Reports/diagnoses-by-date",
    { params }
  );
  if (!Array.isArray(data)) return 0;
  return data.reduce((sum, x) => sum + Number(x?.count ?? 0), 0);
}

/** Gọi /api/Reports/top-diseases và map về { name, count } */
async function fetchTopDiseases(
  take = 5
): Promise<Array<{ name: string; count: number }>> {
  const { data } = await http.get<Array<{ disease?: string; count: number }>>(
    "/api/Reports/top-diseases",
    { params: { take } }
  );
  if (!Array.isArray(data)) return [];
  return data
    .map((x) => ({
      name: (x?.disease ?? "").trim(),
      count: Number(x?.count ?? 0),
    }))
    .filter((x) => x.name);
}

/** HÀM CHÍNH DÀNH CHO DASHBOARD: GHÉP 3 API THÀNH OVERVIEW */
export async function getOverview(): Promise<Overview> {
  const [counts, diagnosesThisMonth, topDiseases] = await Promise.all([
    fetchCounts(),
    fetchDiagnosesThisMonth(),
    fetchTopDiseases(5),
  ]);

  return {
    totalPatients: counts.patients,
    totalDoctors: counts.doctors,
    diagnosesThisMonth,
    topDiseases,
  };
}

/** (Tuỳ chọn) Expose thêm nếu trang khác cần dùng trực tiếp */
export async function getDoctorWorkload(): Promise<
  Array<{ doctor: string; count: number }>
> {
  const { data } = await http.get<Array<{ doctor: string; count: number }>>(
    "/api/Reports/doctor-workload"
  );
  return Array.isArray(data) ? data : [];
}
