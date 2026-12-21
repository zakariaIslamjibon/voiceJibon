# Accessibility review

Use native tab traversal, labeled selectors, explicit compact button names, tooltips, heading level 1, current item status, status text and a polite engine announcement. Preserve visible system focus and selected state. Text inputs retain Unicode. Never signal missing consent with color alone.

Check Ctrl+K, Enter, Escape, Tab and Shift+Tab at each focus transition. Test Ctrl+Enter only with a ready local narrator. Review text scaling, narrow layouts and expanded forms with Narrator. Manually test contrast themes and device changes on a dedicated Windows test profile. Do not modify a user's system settings. Review dynamic action titles, dialog focus return and graph editing with assistive technology. See [evidence](DESIGN_QA_REPORT.md).
