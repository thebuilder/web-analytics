# Agents

## UI and copy

These rules cover the backoffice UI, the docs site and the README. Every flourish has to tell the
reader something: where they are, what changed, or what to do next. If it only makes the page look
busier or more "modern", cut it. Source: [LLM UI Smells](https://gist.github.com/birep/bb865b2799d3f86d55fde62d7911afbb).

- No eyebrows. No small uppercase labels, `//` prefixes or `01`/`02` kicker numbers above headings
  or cards. A section starts with its gradient line and its heading.
- Write plain, literal copy about the reader's task. No marketing verbs (elevate, supercharge,
  unleash, seamless, empower), no slogans, and no "not just X, it's Y". Don't repeat the same
  heading formula ("Built for…") across pages.
- Don't leak how it was built. Copy explains what the package does for the site, not the tech stack,
  the prompt or the server's internal state.
- Keep panels short. One plain sentence per panel, short labels, and explanations in a tooltip or
  behind a toggle. Never a bare number without context.
- Badges and status pills are for states that need attention (failed, disconnected, syncing).
  Don't show one for the normal state, and only animate one while work is running.
- One accent colour for actions: the family violet (`DOCS_ACCENT` in `@thebuilder/umbraco-docs`).
  Links that navigate use it; secondary actions stay grey until hover. The blue-violet-pink gradient
  belongs to the logos and the line above section headings. Don't add other gradients, glows or
  background blobs to decorate a page.
- Separate content with spacing, type and dividers, not cards inside cards.
- No emoji in UI, headings or buttons. Use the Umbraco icon set in the backoffice.
- Motion has to follow something: a state change, or the reader's own scrolling.
