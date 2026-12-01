# AI-Assisted Development

This folder contains machine-readable product context, coding standards, and specifications for AI coding agents. It is part of how we support and 
govern AI-assisted development at the Ministry of Health, Directorate of Health and Digital Health.

## Our Position

1. **We encourage AI-assisted development.** We expect AI tools to be used as part of day-to-day development work.
2. **We publish guidance to support it.** This `.agent/` folder distills our handbooks and guidelines into a format AI agents consume directly.
3. **We require proper procedures.** AI-assisted development without guard rails, quality gates, and documented review is not acceptable.
4. **We require a human in the loop.** A qualified human must review, validate, and approve all AI-generated or AI-modified output before it is integrated.
5. **We measure and report on AI usage.** Teams should expect to be encouraged but also challenged on their use — or over-reliance.
6. **The developer is accountable.** AI is a tool, not an author. The developer who submits AI-assisted code bears full responsibility for its correctness, security, and compliance.

> [!IMPORTANT]
> The `.agent/` folder does not constitute a complete or authoritative specification. Information may be incomplete, outdated, or inaccurate, and 
> instructions may change without notice as requirements and technologies evolve.

## Healthcare Context

AI tools must not process real patient data unless explicitly authorized with appropriate safeguards. AI must not independently perform clinical, diagnostic, or treatment decisions. All AI-assisted output in clinical systems must be traceable and auditable.

For the full policy — including permitted and restricted uses, regulatory obligations under the EU AI Act and GDPR, and icelandic policy 
definitions — refer to the section that discusses AI in software development in our published Developer Handbook (*Þróunarhandbók*).

## Folder Structure

| Folder | Purpose |
|---|---|
| `product/` | Product mission, roadmap, and tech stack |
| `standards/` | Coding standards organized by category |
| `specs/` | Shaped feature specifications |
| `config.yml` | .agent configuration |

## Further Reading

- [Digital Health homepage](http://stafraenheilsa.is/) — published policy documents
- [Samples and AI prompts](https://github.com/Stafraen-Heilsa-Samples) — review prompts, code samples, reference architecture, and coding standards
- [.agent documentation](https://buildermethods.com/agent-os)

> [!NOTE]
> Any use of AI systems within the scope of this repository shall comply with the EU Artificial Intelligence Act, the General Data Protection Regulation (GDPR), applicable healthcare legislation, and relevant medical device regulation where applicable. AI systems shall be used strictly as assistive tools under effective human oversight and shall not independently perform clinical decision-making functions. The Contractor shall implement a documented risk management process proportionate to system criticality, ensure traceability of AI-assisted outputs, and maintain appropriate technical and organizational safeguards. Where AI components may qualify as high-risk systems under the EU AI Act, the Contractor shall ensure conformity assessment obligations are fulfilled prior to deployment.
