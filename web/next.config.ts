import type { NextConfig } from "next";

// Static files only: the C# program serves them and answers /api
const nextConfig: NextConfig = {
  output: "export",
  turbopack: {
    rules: { "*.css": { loaders: ["@tailwindcss/turbopack"], as: "*.css" } },
  },
};

export default nextConfig;