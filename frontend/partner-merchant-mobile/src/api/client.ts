const APIM_BASE_URL = process.env.EXPO_PUBLIC_APIM_BASE_URL ?? "https://example-apim.azure-api.net";
const APIM_SUBSCRIPTION_KEY = process.env.EXPO_PUBLIC_APIM_SUBSCRIPTION_KEY ?? "";

export interface MobileDashboard {
  collections: number;
  payouts: number;
  reconciliations: number;
  alerts: number;
}

export async function getMobileDashboard(): Promise<MobileDashboard> {
  const response = await fetch(`${APIM_BASE_URL}/merchant/mobile/dashboard`, {
    headers: {
      "Ocp-Apim-Subscription-Key": APIM_SUBSCRIPTION_KEY,
      "x-client-channel": "partner-merchant-mobile"
    }
  });

  if (!response.ok) {
    return { collections: 0, payouts: 0, reconciliations: 0, alerts: 0 };
  }

  return (await response.json()) as MobileDashboard;
}
