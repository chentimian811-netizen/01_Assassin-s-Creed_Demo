---
name: correct
description: "仅在用户点名 correct 时排查 Unity 项目中反复发生的错误。找出重复证据，提出可验证的防错方案。默认只读，不自动改代码或提交。"
metadata:
  source: "https://github.com/cursor/plugins/blob/37a77f767cd0a409a746e00bff005f6a9166d218/pstack/skills/correct/SKILL.md"
  license: MIT
---

# Correct

仅在用户明确点名 correct 并要求处理重复错误时运行。以下是设计备选方案。默认只读，先报告证据、建议差异和验证方法。只有用户明确授权修复时才按范围改动，绝不自行提交或推送。

The operator keeps correcting agents in this repo for the same mistakes. Propose how to prevent the next occurrence. Apply the following design options only within authorized scope.

Assume every contributor is an agent that sees only the files it opened, copies the nearest example, and takes the shortest path that compiles. Design the repo so a change that looks right from one file is right for the whole repo.

## Find the mistake classes

First, read recent commits, reverts, review comments, agent instruction files, and comments that explain workarounds. Group the mistakes into classes. A class counts once it has happened twice.

## Fix each class at the highest level that works

1. **Eliminate it with architecture.** Give each piece of state one owner and each task one supported way. Hide internals so the wrong import fails. Replace hand-synced lists with one source of truth. Delete old ways and dead code an agent would copy.
2. **Enforce it with types so the bad state can't be written.** If bad code still compiles, add a lint or CI check whose error names the file, type, or function to use instead. If the pattern is already common, fail only when a change adds more.
3. **Test the behavior.** Identify any test that still passes when the behavior it checks breaks, or that fails when only the internals change.
4. **Write docs or agent rules last, only for judgment calls.** Nothing fails when an agent skips them.

## Unity 项目验证

从项目 AGENTS.md、CLAUDE.md 和对应技能开始。按独立发生的实例计数，同一报错重复打印只算一次。证据不足两次的列为观察项。区分实际缺陷与个人偏好。

例如若发现多处直接改写 Time.timeScale，核对 HitStopManager 的职责和例外，再考虑收紧调用入口、静态检查或增加可复现的 Play 测试。先证明检查能发现旧错误，再确认修复后的结果。无法运行时明确标记未验证，给出最短复现步骤。不要修改第三方目录、清空玩家数据或假设已有 CI。

列出每类问题的证据、首选措施、未选择其他方案的原因、验证结果。在报告中将规则与执行检查逐项对应。仅在获准时更新项目规则或测试。
