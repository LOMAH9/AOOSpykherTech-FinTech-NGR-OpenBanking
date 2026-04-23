import { getMerchantDashboard } from "@/lib/api-client";

export default async function PartnerMerchantHome() {
  const dashboard = await getMerchantDashboard();

  return (
    <main className="min-h-screen p-6">
      <div className="mx-auto max-w-5xl rounded-3xl bg-panel/80 p-6 backdrop-blur-sm">
        <h1 className="text-2xl font-semibold">Partner Merchant Workspace</h1>
        <p className="mt-2 text-sm text-ink/80">Onboarding, consent, collections, payouts and reconciliation through APIM.</p>

        <section className="mt-6 grid gap-4 md:grid-cols-2">
          <Stat title="Collections Today" value={dashboard.collectionsToday} />
          <Stat title="Payouts Today" value={dashboard.payoutsToday} />
          <Stat title="Open Disputes" value={dashboard.openDisputes} />
          <Stat title="Webhook Failures" value={dashboard.webhookFailures} />
        </section>
      </div>
    </main>
  );
}

function Stat({ title, value }: { title: string; value: number }) {
  return (
    <article className="rounded-2xl border border-ink/20 p-4">
      <p className="text-sm text-ink/75">{title}</p>
      <p className="mt-2 text-2xl font-bold text-accent">{value}</p>
    </article>
  );
}
