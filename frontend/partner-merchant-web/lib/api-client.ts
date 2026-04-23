const APIM_BASE_URL = process.env.APIM_BASE_URL ?? "https://example-apim.azure-api.net";
const APIM_SUBSCRIPTION_KEY = process.env.APIM_SUBSCRIPTION_KEY ?? "";

export interface MerchantDashboard {
  collectionsToday: number;
  payoutsToday: number;
  openDisputes: number;
  webhookFailures: number;
}

export async function getMerchantDashboard(): Promise<MerchantDashboard> {
  try {
    const response = await fetch(`${APIM_BASE_URL}/merchant/dashboard`, {
      method: "GET",
      headers: {
        "Ocp-Apim-Subscription-Key": APIM_SUBSCRIPTION_KEY,
        "x-client-channel": "partner-merchant-web"
      },
      cache: "no-store"
    });

    if (!response.ok) {
      return {
        collectionsToday: 0,
        payoutsToday: 0,
        openDisputes: 0,
        webhookFailures: 0
      };
    }

    return (await response.json()) as MerchantDashboard;
  } catch {
    return {
      collectionsToday: 0,
      payoutsToday: 0,
      openDisputes: 0,
      webhookFailures: 0
    };
  }
}
