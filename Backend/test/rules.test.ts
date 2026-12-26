import assert from "node:assert/strict";
import { test } from "node:test";
import limits from "../src/limits.json" with { type: "json" };
import { isPlausible, maxScore, readReport, type MatchReport } from "../src/rules.ts";

const mode = limits.modes[0]!;
const valid = { matchId: "0b0e7a3e-3c1f-4c55-9d9a-6f2f6f0a1b2c", mode: mode.id, score: 3000, shots: 200, hits: 100, kills: 12, bossDefeated: true };
const report = (change: Partial<MatchReport> = {}): MatchReport => ({ ...valid, mode, ...change });

test("trận bình thường được nhận", () => {
  assert.deepEqual(readReport(valid), report());
  assert.ok(isPlausible(report()));
});

test("dữ liệu sai dạng bị loại", () => {
  const changes: Record<string, unknown>[] = [
    { matchId: "x" }, { matchId: undefined }, { mode: "free" }, { mode: "__proto__" }, { score: 0 }, { score: -5 }, { score: 1.5 },
    { score: "3000" }, { score: 2 ** 31 }, { shots: null }, { hits: -1 }, { kills: Number.NaN }, { bossDefeated: 1 },
  ];
  for (const change of changes) assert.equal(readReport({ ...valid, ...change }), null, JSON.stringify(change));
  for (const body of [null, undefined, 5, "a", []]) assert.equal(readReport(body), null);
});

test("số vô lý bị loại", () => {
  const changes: Partial<MatchReport>[] = [
    { shots: mode.maxShots + 1 },
    { hits: 201 },
    { hits: 1, kills: limits.maxTargetsPerShot + 1 },
    { shots: mode.maxShots, hits: mode.maxShots, kills: mode.maxKills + 1 },
    { kills: 0 },
    { score: maxScore(report()) + 1 },
    { hits: 0, kills: 0, bossDefeated: false, score: 1 },
  ];
  for (const change of changes) assert.equal(isPlausible(report(change)), false, JSON.stringify(change));
});

test("điểm đúng bằng mức cao nhất vẫn được nhận", () => {
  assert.ok(isPlausible(report({ score: maxScore(report()) })));
  // 2 phát, 2 mục tiêu: hệ số 1 rồi 2.
  const two = maxScore({ mode, hits: 2, kills: 2, bossDefeated: false });
  assert.equal(two, Math.ceil(Math.min(mode.maxDamage, 2 * limits.maxDamagePerShot) * limits.pointsPerDamage + 3 * limits.maxTargetPoints));
});
