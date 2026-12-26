import { api } from "./client";

export interface CounterRun {
  count: number;
  steps: {
    startMs: number;
    endMs: number;
    before: number;
    after: number;
  }[];
}

export interface ConcurrencyResult {
  sequential: CounterRun;
  unsafe: CounterRun;
  atomic: CounterRun;
}

export function runConcurrencyLab(workers: number) {
  return api.write<ConcurrencyResult>("/system/concurrency", "POST", {
    workers,
  });
}
