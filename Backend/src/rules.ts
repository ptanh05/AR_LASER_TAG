import limits from "./limits.json" with { type: "json" };

export type Mode = (typeof limits.modes)[number];

export interface MatchReport {
  matchId: string;
  mode: Mode;
  score: number;
  shots: number;
  hits: number;
  kills: number;
  bossDefeated: boolean;
}

const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;

export const findMode = (id: unknown): Mode | undefined => limits.modes.find((mode) => mode.id === id);

export const isAvatar = (value: unknown): value is number => isCount(value) && value < limits.avatarCount;

/** Đọc dữ liệu trận từ máy khách. Sai kiểu, thiếu trường hoặc chế độ lạ thì trả về null. */
export function readReport(body: unknown): MatchReport | null {
  if (typeof body !== "object" || body === null) return null;
  const { matchId, mode: modeId, score, shots, hits, kills, bossDefeated } = body as Record<string, unknown>;
  const mode = findMode(modeId);
  if (!mode || typeof matchId !== "string" || !uuid.test(matchId)) return null;
  if (!isCount(score) || score === 0 || !isCount(shots) || !isCount(hits) || !isCount(kills)) return null;
  if (typeof bossDefeated !== "boolean") return null;
  return { matchId, mode, score, shots, hits, kills, bossDefeated };
}

/**
 * Điểm này có thể đạt được theo luật của game không. Trận chạy trên máy người chơi nên máy chủ
 * chỉ loại được số vô lý, không chứng minh được điểm là thật.
 */
export function isPlausible(report: MatchReport): boolean {
  const { mode, score, shots, hits, kills, bossDefeated } = report;
  if (shots > mode.maxShots || hits > shots) return false;
  if (kills > mode.maxKills || kills > hits * limits.maxTargetsPerShot) return false;
  if (bossDefeated && kills === 0) return false;
  return score <= maxScore(report);
}

export function maxScore({ mode, hits, kills, bossDefeated }: Omit<MatchReport, "score" | "shots" | "matchId">): number {
  const damage = Math.min(mode.maxDamage, hits * limits.maxDamagePerShot);
  let points = damage * limits.pointsPerDamage + chainTotal(kills) * limits.maxTargetPoints;
  if (bossDefeated) points += Math.max(0, limits.bossPoints - limits.maxTargetPoints) * limits.maxMultiplier;
  return Math.ceil(points);
}

/** Tổng hệ số nhân khi hạ liên tiếp: 1, 2, 3, 3, 3… */
function chainTotal(kills: number): number {
  const rampUp = Math.min(kills, limits.maxMultiplier);
  return (rampUp * (rampUp + 1)) / 2 + (kills - rampUp) * limits.maxMultiplier;
}

function isCount(value: unknown): value is number {
  return Number.isInteger(value) && (value as number) >= 0 && (value as number) <= 2_147_483_647;
}
