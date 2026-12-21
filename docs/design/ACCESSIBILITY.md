# Signature accessibility assessment

The reference pairs below use sRGB relative luminance. Foreground on light canvas measures 17.02 to 1, secondary text 5.53 to 1, secondary on navigation 5.24 to 1, accent on white 5.47 to 1 and accent on navigation 4.97 to 1. Dark foreground on surface measures 15.46 to 1, secondary on secondary surface 6.66 to 1 and accent on navigation 12.13 to 1.

Divider contrast is only 1.26 to 1 on light surfaces and 1.27 to 1 on dark surfaces. Never rely on these lines alone for a required input boundary. Use stronger system strokes for interactive outlines. Verify hover, pressed, focus and disabled states individually. Some waveform strokes lose contrast when downsampled. Keep exact text duration, keyboard seek and numerical time available.

View 81 illustrates a high-contrast focus treatment. It does not demonstrate Windows contrast integration. In WinUI, use system highlight and text resources and expose selection with both text and a marker. Give waveform and timeline regions a nonvisual time and range alternative. Announce input errors locally, suppress decorative covers and restore focus after menu, dialog and layout changes. Require permission through ordinary named controls before any capture. Respect reduced motion. Recheck Bengali vowel positioning, IME composition, multilingual clipboard and screen reader language switching in the actual editor.

## Native test checklist

Use native tab traversal, labeled selectors, explicit compact button names, tooltips, heading level 1, current item status, status text and a polite engine announcement. Preserve visible system focus and selected state. Text inputs retain Unicode. Never signal missing consent with color alone.

Check Ctrl+K, Enter, Escape, Tab and Shift+Tab at each focus transition. Test Ctrl+Enter only with a ready local narrator. Review text scaling, narrow layouts and expanded forms with Narrator. Manually test contrast themes and device changes on a dedicated Windows test profile. Do not modify a user's system settings. Review dynamic action titles, dialog focus return and graph editing with assistive technology. See [evidence](DESIGN_QA_REPORT.md).
