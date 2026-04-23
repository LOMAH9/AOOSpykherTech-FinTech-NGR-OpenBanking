import { getAdminDashboardSummary } from "@/lib/api-client";

export default async function AdminHomePage() {
  const summary = await getAdminDashboardSummary();

  return (
    <main className="min-h-screen p-6 md:p-10">
      <section className="mx-auto max-w-6xl rounded-3xl bg-card p-6 shadow-xl">
        <h1 className="font-mono text-2xl md:text-3xl">Admin Operations Command Center</h1>
        <p className="mt-2 text-sm text-slate-600">APIM-only integration path with redacted audit telemetry.</p>

        <div className="mt-6 grid gap-4 md:grid-cols-3">
          <MetricCard label="Merchants" value={summary.merchantCount.toString()} />
          <MetricCard label="Open Disputes" value={summary.openDisputes.toString()} />
          <MetricCard label="Risk Alerts" value={summary.riskAlerts.toString()} />
        </div>
      </section>
    </main>
  );
}

function MetricCard({ label, value }: { label: string; value: string }) {
  return (
    <article className="rounded-2xl border border-slate-200 p-4">
      <p className="text-xs uppercase tracking-wide text-slate-500">{label}</p>
      <p className="mt-2 text-2xl font-semibold text-brand">{value}</p>
    </article>
  );
}
