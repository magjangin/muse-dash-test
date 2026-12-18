[한국어](../../docs/getting-started/MODDING_MINDSET.md) · [English](MODDING_MINDSET.md) · [日本語](../../docs-ja/getting-started/MODDING_MINDSET.md) · [简体中文](../../docs-zh-CN/getting-started/MODDING_MINDSET.md)

> This is a translation of the Korean document.

# What Really Matters in Modding

Don't be intimidated by syntax. What matters is exploration and problem solving.

## Syntax Is Not Hard

Harmony is not a new language. `[HarmonyPatch(...)]` is just a C# attribute (a metadata tag), and special parameters like `__instance` or `ref value` are not special syntax either—they are simply **naming conventions** that Harmony reads at runtime via reflection. Reflection isn't specific to Harmony either; it's a standard .NET feature. Inside `{}` is 100% ordinary C#, and the only special parts are the method signature (parameter naming conventions) and the meaning of the return value.

Because Unity games themselves are built in C#, you can reuse almost all of the C# skills you already know. There's no need to feel burdened by having to learn a new syntax.

## Why It Actually Takes Long

What modders spend time on isn't syntax, it's these three things:

1. **Exploration** — Finding where a desired feature lives inside compiled code without source. Names may be obfuscated, or there may be no documentation at all.
2. **Debugging / Hypothesis Testing** — "It's probably here" → add logging → run → check → revise hypothesis. Breakpoints often don't work well, so you have to iterate several times using logs.
3. **Predicting Side Effects** — Fixing one place can break another. Example: the victory screen (`OnShowVictory`) is called synchronously inside `GameMusic.BattleEnd`, and if you clean up injected media resources at that point, `BattleEnd` itself blows up with an NRE and the result screen never appears. That wasn't a syntax mistake—it came from not knowing the timing and call order.

On top of that, when the game updates, the hook points you found can disappear, forcing you to repeat steps 1–3 all over again.

## How Experience Builds Up

Mindlessly repeating things is different from repetition that builds experience.

- Whenever you get stuck, write down at least one line about why it took so long (the `docs/` and `Diagnostics/` folders in this project are the result of doing that).
- Don't just repeat the same kind of problem—touch different areas evenly, such as UI, DB, audio, and chart parsing.
- Don't stop after fixing a bug; dig one level deeper into *why* it happened to extract the underlying principle. That way, you can avoid the same trap ahead of time in a completely different area next time.
- Occasionally read other people's mod code—not to copy-paste, but to understand *why* they wrote it that way.

## Collaborating with AI

AI knows a vast number of patterns like "in this situation, people usually use this pattern." However, what actually happens in *this* build of *this* game cannot be known from patterns alone—it can only be confirmed by running the game and inspecting logs. That is the exact reason this project has so many safeguards like `PatchHealthCheck` and `FeatureGuard`: whether it's an AI or a human, you need mechanisms where the game itself actually verifies the hypotheses you form.
