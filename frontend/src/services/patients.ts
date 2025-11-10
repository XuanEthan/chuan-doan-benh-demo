// src/services/patients.ts
import { http } from "@/lib/http";

/* ================== Kiểu dữ liệu ================== */
export interface Patient {
  patientId: number;
  fullName: string;
  dob: string; // ISO yyyy-MM-dd
  gender: "Nam" | "Nữ";
}

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface Diagnosis {
  diagnosisId: number;
  diagnosedAt: string; // ISO datetime
  doctorName?: string;
  diseaseName?: string;
  result?: string;
  confidence?: number | null;
}

/* ================== Helpers ================== */
function vn(str: string): string {
  return (str ?? "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase();
}

function mapSortField(sort?: string): string | undefined {
  if (!sort) return undefined;
  const map: Record<string, string> = {
    fullName: "FullName",
    dob: "Dob",
    gender: "Gender",
    createdAt: "CreatedAt",
    email: "Email",
  };
  return map[sort] ?? sort;
}

/* ================== Bệnh nhân ================== */
// Lấy danh sách bệnh nhân (tìm kiếm, phân trang, sắp xếp)
export async function fetchPatients(params: {
  q?: string;
  sort?: string;
  dir?: "asc" | "desc";
  page?: number;
  pageSize?: number;
}): Promise<Paged<Patient>> {
  const { q, sort, dir = "asc", page = 1, pageSize = 8 } = params ?? {};

  // Gửi nhiều alias để tương thích các backend khác nhau
  const query = {
    q,
    keyword: q,
    search: q,
    term: q,
    sort: mapSortField(sort),
    orderBy: mapSortField(sort),
    dir,
    order: dir,
    page,
    pageNumber: page,
    pageIndex: page - 1, // nếu BE dùng 0-based
    pageSize,
    size: pageSize,
    limit: pageSize,
  };

  const { data } = await http.get("/api/Patients", { params: query });

  // Case A: BE trả dạng phân trang {items,total,...}
  if (data && Array.isArray(data.items)) {
    return {
      items: data.items as Patient[],
      total: Number(data.total ?? data.items.length),
      page: Number(data.page ?? page),
      pageSize: Number(data.pageSize ?? pageSize),
    };
  }

  // Case B: BE trả mảng thuần -> tự lọc/sort/paginate ở client
  const list: Patient[] = Array.isArray(data) ? (data as Patient[]) : [];

  // Lọc không dấu theo họ tên (mở rộng thêm nếu có email/phone)
  let filtered = list;
  if (q && q.trim()) {
    const needle = vn(q.trim());
    filtered = list.filter((p) => vn(p.fullName).includes(needle));
  }

  // Sắp xếp client-side
  const s = (sort ?? "fullName") as keyof Patient;
  const dirSign = dir === "desc" ? -1 : 1;
  filtered.sort((a: any, b: any) => {
    const av = (a as any)[s];
    const bv = (b as any)[s];
    const sa = typeof av === "string" ? vn(av) : av ?? "";
    const sb = typeof bv === "string" ? vn(bv) : bv ?? "";
    if (sa < sb) return -1 * dirSign;
    if (sa > sb) return 1 * dirSign;
    return 0;
  });

  // Phân trang client-side
  const start = (page - 1) * pageSize;
  const items = filtered.slice(start, start + pageSize);

  return { items, total: filtered.length, page, pageSize };
}

// Tạo bệnh nhân mới
export async function createPatient(p: Omit<Patient, "patientId">) {
  const payload = {
    ...p,
    dob: p.dob ? p.dob.slice(0, 10) : "", // chuẩn yyyy-MM-dd
  };
  const { data } = await http.post("/api/Patients", payload);
  return data as Patient;
}

// Cập nhật bệnh nhân
export async function updatePatient(id: number, p: Omit<Patient, "patientId">) {
  const payload = {
    ...p,
    patientId: id, // Backend có thể cần Id
    dob: p.dob ? p.dob.slice(0, 10) : "", // chuẩn yyyy-MM-dd
  };
  const { data } = await http.put(`/api/Patients/${id}`, payload);
  return data as Patient;
}

// Xóa bệnh nhân
export async function deletePatient(id: number) {
  await http.delete(`/api/Patients/${id}`);
}

// Lấy chi tiết bệnh nhân
export async function getPatient(id: number) {
  const { data } = await http.get(`/api/Patients/${id}`);
  return data as Patient;
}

/* ================== Chẩn đoán ================== */
// Lịch sử chẩn đoán của bệnh nhân
export async function getPatientDiagnoses(id: number) {
  const { data } = await http.get(`/api/DiagnosisResults/${id}`);

  // Chuẩn hóa 1 item theo key UI; vẫn hỗ trợ fallback cho các BE khác
  const mapOne = (x: any): Diagnosis => {
    // diseaseName: ưu tiên field đã chuẩn hóa; fallback sang "diseases" (chuỗi) hoặc "result/summary"
    const diseaseName =
      x.diseaseName ??
      x.diseases ??
      (typeof x.result === "string" ? x.result : x.summary);

    // diagnosedAt: ưu tiên key chuẩn; fallback sang diagnoseDate
    const diagnosedAt = x.diagnosedAt ?? x.diagnoseDate ?? "";

    // confidence: nếu không có thì để null (UI sẽ hiển thị "—")
    const confidence =
      x.confidence !== undefined
        ? x.confidence
        : x.score !== undefined
        ? x.score
        : null;

    return {
      diagnosisId: x.diagnosisId ?? x.id ?? 0,
      diagnosedAt,
      doctorName: x.doctorName ?? x.doctor?.fullName ?? "",
      diseaseName: typeof diseaseName === "string" ? diseaseName : "",
      result:
        x.result ??
        x.summary ??
        // nếu backend chỉ có "DoctorAdvice" / "MedicinesAdvice", ta tạm rút gọn làm result
        x.doctorAdvice ??
        x.medicinesAdvice ??
        undefined,
      confidence,
    };
  };

  const list: Diagnosis[] = Array.isArray(data) ? data.map(mapOne) : [];

  // Sắp xếp giảm dần theo thời gian chẩn đoán
  return list.sort(
    (a, b) =>
      new Date(b.diagnosedAt || 0).getTime() -
      new Date(a.diagnosedAt || 0).getTime()
  );
}
