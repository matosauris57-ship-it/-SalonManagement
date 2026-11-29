/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{js,ts,jsx,tsx}"],
  darkMode: ["selector", '[data-theme="dark"]'],
  theme: {
    extend: {
      colors: {
        accent: {
          DEFAULT: "#be185d",
          soft: "#f8edf1",
          ink: "#8f1246",
        },
        salon: {
          bg: "var(--bg)",
          surface: "var(--surface)",
          surface2: "var(--surface-2)",
          ink: "var(--ink)",
          text: "var(--text)",
          muted: "var(--muted)",
          line: "var(--line)",
        },
      },
      fontFamily: {
        display: ["Italiana", "Georgia", "serif"],
        body: ["Raleway", "system-ui", "sans-serif"],
        mono: ["DM Mono", "ui-monospace", "monospace"],
      },
      borderRadius: {
        salon: "18px",
      },
    },
  },
  plugins: [],
};
