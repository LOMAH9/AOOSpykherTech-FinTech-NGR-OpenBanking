import { useEffect, useState } from "react";
import { SafeAreaView, Text, View, ActivityIndicator, StyleSheet } from "react-native";
import { getMobileDashboard, type MobileDashboard } from "@/api/client";

export default function App() {
  const [data, setData] = useState<MobileDashboard | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    void (async () => {
      const dashboard = await getMobileDashboard();
      setData(dashboard);
      setLoading(false);
    })();
  }, []);

  return (
    <SafeAreaView style={styles.root}>
      <Text style={styles.title}>Merchant Operations</Text>
      {loading ? (
        <ActivityIndicator color="#00a8e8" />
      ) : (
        <View style={styles.grid}>
          <Metric label="Collections" value={data?.collections ?? 0} />
          <Metric label="Payouts" value={data?.payouts ?? 0} />
          <Metric label="Reconciliations" value={data?.reconciliations ?? 0} />
          <Metric label="Alerts" value={data?.alerts ?? 0} />
        </View>
      )}
    </SafeAreaView>
  );
}

function Metric({ label, value }: { label: string; value: number }) {
  return (
    <View style={styles.card}>
      <Text style={styles.label}>{label}</Text>
      <Text style={styles.value}>{value}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
    backgroundColor: "#0b132b",
    padding: 20,
    gap: 20,
  },
  title: {
    color: "#e0fbfc",
    fontSize: 24,
    fontWeight: "700",
  },
  grid: {
    gap: 12,
  },
  card: {
    backgroundColor: "#1c2541",
    borderRadius: 14,
    padding: 14,
  },
  label: {
    color: "#9fb3c8",
    fontSize: 13,
  },
  value: {
    color: "#5bc0eb",
    fontSize: 22,
    fontWeight: "700",
    marginTop: 6,
  },
});
