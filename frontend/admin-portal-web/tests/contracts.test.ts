import { describe, expect, it } from "vitest";
import type { AdminDashboardSummary } from "@/lib/api-client";

describe("admin contracts", () => {
  it("matches typed response shape", () => {
    const payload: AdminDashboardSummary = { merchantCount: 1, openDisputes: 2, riskAlerts: 3 };
    expect(payload.riskAlerts).toBeTypeOf("number");
  });
});
