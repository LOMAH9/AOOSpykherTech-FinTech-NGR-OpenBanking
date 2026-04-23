import { describe, expect, it } from "vitest";
import type { MerchantDashboard } from "@/lib/api-client";

describe("merchant dashboard type contract", () => {
  it("uses numeric counters", () => {
    const model: MerchantDashboard = {
      collectionsToday: 1,
      payoutsToday: 1,
      openDisputes: 0,
      webhookFailures: 0,
    };

    expect(model.collectionsToday).toBeTypeOf("number");
  });
});
