/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ["./app/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        base: "#081c15",
        ink: "#d8f3dc",
        panel: "#1b4332",
        accent: "#52b788"
      }
    }
  },
  plugins: []
};
