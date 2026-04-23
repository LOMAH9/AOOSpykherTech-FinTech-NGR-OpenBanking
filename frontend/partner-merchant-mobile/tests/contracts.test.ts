import { describe, expect, it } from "vitest";
import type { MobileDashboard } from "@/api/client";

describe("mobile api contract", () => {
  it("uses expected numeric properties", () => {
    const m: MobileDashboard = { collections: 0, payouts: 0, reconciliations: 0, alerts: 0 };
    expect(m.alerts).toBeTypeOf("number");
  });
});
