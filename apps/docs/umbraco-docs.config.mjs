import { DOCS_ACCENT } from "@thebuilder/umbraco-docs";
import { defineOgConfig } from "@thebuilder/umbraco-docs/og";
import { fileURLToPath } from "node:url";

export default defineOgConfig({
  contentDir: fileURLToPath(new URL("./docs", import.meta.url)),
  publicDir: fileURLToPath(new URL("./public", import.meta.url)),
  // Social sites cache a share image by its address, so a redesign needs a new folder here, in each page's seo.image
  // and in the landing page's ogImage.
  prefix: "/og/v2",
  brand: "TheBuilder · Web Analytics",
  // The card is always dark, so its glow takes the shared accent's dark shade.
  accent: DOCS_ACCENT.dark,
  logo: "/logo-mark.svg",
  root: {
    title: "Web Analytics",
    description: "Bring Vercel Web Analytics and Plausible reports into the Umbraco backoffice.",
  },
});
