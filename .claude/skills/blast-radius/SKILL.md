---
name: blast-radius
description: "分析当前 Unity 项目改动可能引发的连锁问题。用户点名 blast-radius 或要求检查改动影响、回归风险、隐藏依赖时使用。检查场景、预制体、事件时序和关键假设的验证证据。"
metadata:
  source: "https://github.com/cursor/plugins/blob/37a77f767cd0a409a746e00bff005f6a9166d218/pstack/skills/blast-radius/SKILL.md"
  license: MIT
---

# Blast radius

Find what a change breaks somewhere else, before it ships. Use for "blast radius of X", "what could this break", or reviewing a small diff you don't trust yet.

Companion to `how` and `why`. `how` tells you what the code does. `why` tells you why it's shaped that way. Blast radius tells you what it breaks somewhere else.

Listing the callers is not the job. The agent can grep those in a second. The job is the breakage grep won't show you.

## Don't trust your own writeup

A blast-radius writeup that sounds right is worthless. It reads as convincing whether or not it's true. So don't hand back the writeup. Find the one or two facts the whole thing depends on and prove them by running code.

### How sure are you

For each fact the change's safety depends on, get it as far down this list as is cheap, and say where it stopped.

1. You said so. Worthless on its own.
2. You pointed at the line. A real `file:line`, or the library's own source.
3. You showed the bad case can't happen. You walked the failure step by step and it doesn't reach.
4. You ran it. A script or test that calls the real code and fails loud if you're wrong.
5. You reproduced it in the running app.

Step 4 is usually one small script that imports the same library the app ships and calls the exact function you're worried about.

## Steps

1. Read the change. The diff, the symbols it adds, changes, and deletes, and what it now does differently, including the part the diff doesn't spell out. If a PR is in scope, inspect its diff and commits. Otherwise use the local change.
2. Find the one fact it's safe because of. Most changes that look risky are safe because of a single fact, like "this call only drops already-dead cache entries and does nothing else". Find that fact. If it holds, most risky cases are cleared at once. Spend your time here, not on a long list of maybes.
3. Look where grep stops. Read the source of the library you call, and check its pinned version and any local patch. Work out when things run: microtasks, unmount and teardown, Solid versus React. Follow what a symbol search misses: the JSON an API returns, a DB column, a wire format, another language reading the same bytes, a feature flag, code three hops downstream.
4. Be honest about each risk. Give it a real chance of happening and a real cost if it does. Keep the risks you confirmed. List the ones you checked and cleared separately. Cite a real `file:line`, a search that finds nothing is still an answer, and never make up a caller or an API.
5. Use a safe existing check or an isolated reproduction. Mark each untested assumption as unproven. For wide changes, check failure paths independently, including teardown and re-entry.

## Unity 项目验证

- 从 AGENTS.md、CLAUDE.md 和项目技能索引确认适用规则。先确认实际改动，再沿 C# 调用、序列化字段、Prefab 与场景的 GUID 引用、事件订阅和退订、动画事件和资源路径查找隐藏影响。
- 战斗改动重点看 DamageRouter、UnitId 和 HitStopManager 的职责。UI 改动检查 UIPaths、预制体、UI 组和重复开关后的监听。只检查与本次改动有关的路径。
- 例如改动顿帧时，验证暂停与顿帧先后重叠、再解除暂停后的时间缩放。按 unity-editor-workflow 选择最小 Play 复现，记录操作、预期和实际结果。静态检查与运行验证分开写。无法运行时列出尚待验证的步骤。
- 分析默认只读。不要为了验证清空存档、修改场景、提交改动或调用外部模型。

## What to hand back

- **What it does.** What changed, including the part that isn't obvious.
- **The one fact it's safe because of.** State it, say which step you got it to, and show the proof. If you couldn't prove it, write unproven.
- **Risks.** Each names how it breaks, the `file:line`, how likely and how bad, and how to check. Paste the proof for the ones that matter.
- **Cleared.** What you checked and why it's fine.
- **Before you merge.** The cheapest test or repro that catches the real bug, including the script you wrote.

Cite real code, use plain language, and keep private data out of the report.

**Reply:** the writeup above, with the one safety fact either proven or marked unproven.
