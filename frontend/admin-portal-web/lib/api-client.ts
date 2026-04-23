const APIM_BASE_URL = process.env.APIM_BASE_URL ?? "https://example-apim.azure-api.net";
const APIM_SUBSCRIPTION_KEY = process.env.APIM_SUBSCRIPTION_KEY ?? "";

export interface AdminDashboardSummary {
  merchantCount: number;
  openDisputes: number;
  riskAlerts: number;
}

export async function getAdminDashboardSummary(): Promise<AdminDashboardSummary> {
  try {
    const response = await fetch(`${APIM_BASE_URL}/admin/dashboard/summary`, {
      method: "GET",
      headers: {
        "Ocp-Apim-Subscription-Key": APIM_SUBSCRIPTION_KEY,
        "x-client-channel": "admin-portal-web",
        "x-correlation-id": crypto.randomUUID(),
      },
      cache: "no-store",
    });

    if (!response.ok) {
      return { merchantCount: 0, openDisputes: 0, riskAlerts: 0 };
    }

    return (await response.json()) as AdminDashboardSummary;
  } catch {
    return { merchantCount: 0, openDisputes: 0, riskAlerts: 0 };
  }
}
