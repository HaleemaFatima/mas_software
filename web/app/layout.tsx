import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = { title: "MAS Simulator", description: "Queuing models and simulation" };

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return <html lang="en"><body>{children}</body></html>;
}