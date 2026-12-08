import api from "./axios";

export type ReportFormat = "pdf" | "xlsx";

function fileName(from: string, to: string, format: ReportFormat) {
  return `informe-${from}-${to}.${format}`;
}

async function readBlobError(data: unknown): Promise<string> {
  if (!(data instanceof Blob)) return "No se pudo exportar el informe.";
  const text = await data.text();
  try {
    const parsed = JSON.parse(text) as { error?: string };
    return parsed.error ?? "No se pudo exportar el informe.";
  } catch {
    return "No se pudo exportar el informe.";
  }
}

export async function downloadFinancialReport(from: string, to: string, format: ReportFormat) {
  if (to < from) throw new Error("La fecha final no puede ser anterior a la inicial.");

  try {
    const res = await api.get("/analytics/financial", {
      params: { from, to, format },
      responseType: "blob",
    });

    const blob = res.data as Blob;
    if (blob.type.includes("json")) {
      throw new Error(await readBlobError(blob));
    }

    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName(from, to, format);
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  } catch (err: unknown) {
    const response = (err as { response?: { data?: unknown } }).response;
    if (response?.data) throw new Error(await readBlobError(response.data));
    if (err instanceof Error) throw err;
    throw new Error("No se pudo exportar el informe.");
  }
}
