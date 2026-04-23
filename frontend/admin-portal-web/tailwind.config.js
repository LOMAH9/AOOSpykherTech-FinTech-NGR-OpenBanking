/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ["./app/**/*.{ts,tsx}", "./components/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        background: "#f5f7fb",
        foreground: "#0d1b2a",
        brand: "#0466c8",
        accent: "#00a6fb",
        card: "#ffffff"
      },
      fontFamily: {
        sans: ["var(--font-manrope)"],
        mono: ["var(--font-space)"]
      }
    },
  },
  plugins: [],
};
