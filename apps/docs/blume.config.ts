import { docsTheme, packageSoftware } from "@thebuilder/umbraco-docs";
import { pageflock } from "@thebuilder/umbraco-docs/analytics";
import { docsHeader } from "@thebuilder/umbraco-docs/header";
import { defineConfig } from "blume";
import { vercel } from "blume/analytics";
import { custom, filesystem } from "blume/sources";

import { githubReleaseChangelogSource } from "./sources/github-releases";
import { webAnalyticsPackage } from "./umbraco-package";

const site = "https://web-analytics.thebuilder.dk";

export default defineConfig({
  title: webAnalyticsPackage.name,
  description: webAnalyticsPackage.summary,
  logo: {
    image: "/logo-mark.svg",
    text: "Web Analytics",
  },
  github: {
    owner: "thebuilder",
    repo: "web-analytics",
    dir: "apps/docs",
  },
  content: {
    sources: [
      filesystem({ root: "docs" }),
      custom(
        githubReleaseChangelogSource({
          owner: "thebuilder",
          repo: "web-analytics",
          site,
        }),
      ),
    ],
  },
  navigation: {
    tabs: [
      // A custom landing page owns "/", so the Docs tab links to the overview
      // while keeping path "/" to stay highlighted across every docs route.
      { label: "Docs", path: "/", href: "/overview" },
      { label: "Changelog", path: "/changelog", href: "/changelog" },
    ],
  },
  redirects: [{ from: "/getting-started", to: "/quickstart", status: 301 }],
  deployment: { site },
  seo: {
    // Package-owned cards are generated into public/og before Blume builds.
    // Disable Blume's generated /og routes so it cannot overwrite them.
    og: { enabled: false },
    // Paints the empty page dark in dark mode while the styles load, instead of white.
    metatags: { "color-scheme": "light dark" },
    // Tells search engines and AI agents what the package is, what it needs and where to get it.
    software: packageSoftware(webAnalyticsPackage),
  },
  // The docs family's shared accent and fonts, so every package site looks alike.
  theme: { ...docsTheme },
  analytics: [vercel(), pageflock("web-analytics-thebuilder-dk")],
  integrations: [docsHeader()],
  agents: {
    llmsTxt: true,
  },
});
