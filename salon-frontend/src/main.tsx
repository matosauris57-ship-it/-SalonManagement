import React from "react";
import ReactDOM from "react-dom/client";
import App from "./App";
import "./index.css";
import { Toaster } from "react-hot-toast";
import { ThemeProvider } from "./theme/ThemeProvider";

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <ThemeProvider>
      <Toaster
        position="top-right"
        toastOptions={{
          success: {
            duration: 3000,
            style: {
              background: "var(--good)",
              color: "#fff",
            },
          },
          error: {
            duration: 4000,
            style: {
              background: "var(--bad)",
              color: "#fff",
            },
          },
        }}
      />
      <App />
    </ThemeProvider>
  </React.StrictMode>
);
