import { randomInt } from "node:crypto";

const titles = ["Xạ Thủ", "Phi Công", "Vệ Binh", "Thợ Săn", "Tia Chớp", "Sao Băng", "Kỵ Sĩ", "Trinh Sát"];

/** Tên do máy chủ đặt, nên bảng xếp hạng không có tên tự gõ cần kiểm duyệt. */
export const randomName = (): string => `${titles[randomInt(titles.length)]} ${randomInt(1000, 10_000)}`;
