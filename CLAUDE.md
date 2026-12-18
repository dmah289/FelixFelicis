## Hard rule — read before anything else

At the start of every session, read `Assets/Horcrux/Agent/horcrux.md` in full, and only that file, to understand my system design philosophy and how I work with AI. For each task, before touching a domain, read in full every rule and skill the routing table in `horcrux.md` names for that task, plus their memory files when present in both tiers (`Assets/Horcrux/Agent/Memory/<name>.md`, `docs/agent-memory/<name>.md`), and strictly follow them; every task that creates or changes anything reads `workflow` and `reuse-gate` this way. Read each file entirely, do not skim; read nothing the table does not call for. Record lessons by `Assets/Horcrux/Agent/Rules/lessons/RULE.md`: generalize to the shared tier first; machine-local memory holds only machine-specific facts. Never edit the developer-only section at the end of `horcrux.md`.

## graphify

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

Rules:
- For codebase questions, first run `graphify query "<question>"` when graphify-out/graph.json exists. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code, run `graphify update .` to keep the graph current (AST-only, no API cost).
