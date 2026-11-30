New-Item -ItemType Directory -Force ".github"

@'
# Project UI/UX Standards

For every frontend design, redesign or UI improvement task:

1. Read and apply the relevant skills in .agents/skills/.
2. Use premium-ui-design for design direction and implementation.
3. Use UI/UX Pro Max to research an appropriate design system.
4. Use frontend-design to avoid generic AI aesthetics.
5. Use premium-ui-review before final delivery.
6. Use web-design-guidelines for accessibility, usability and visual quality.

## Technology constraints

Primary stack:
- HTML5
- Vanilla CSS
- Vanilla JavaScript

Do not introduce a framework without explicit approval.

## Design requirements

- Choose a unique visual direction for each product.
- Do not reuse the same color palette and layout blindly.
- Define CSS design tokens before building components.
- Make desktop and mobile layouts intentionally.
- Implement functional interactions.
- Avoid generic AI-generated UI patterns.

## Delivery requirements

- Run the application when possible.
- Inspect actual rendered UI when browser tools are available.
- Fix visual and responsive issues.
- Never claim visual testing without actually performing it.
- Report important design and implementation decisions.
'@ | Set-Content -Encoding utf8 `
".github/copilot-instructions.md"