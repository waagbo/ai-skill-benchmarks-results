# C# task board, follow-up, built with Matt Pocock's skills 1.3.2 with retro

One run of the test case [csharp-task-board-follow-up](https://github.com/waagbo/ai-skill-benchmarks/tree/HEAD/benchmarks/csharp-task-board-follow-up) from 2026-12-28. An AI agent wrote the application in [`app/`](app). [All runs](https://github.com/waagbo/ai-skill-benchmarks-results)

![The application](screenshots/board.png)

> It goes on from the application of the run `20261228-182518`.

## Result

| | |
| --- | --- |
| Quality | 92.9 of 100 |
| Efficiency | 36.9 of 100 |
| Checks passed | 34 of 34 |
| Effort level | Extra |
| Agent time | 179 minutes |
| Developer time | 33.6 minutes |
| Interruptions | 7 |
| Questions | 13, the suggestion was right in 80% |
| Cost | 19.20 US dollars |

| Criterion | Score | Lowest and highest review |
| --- | --- | --- |
| Requirements | 10.0 | 9.5 to 10 |
| Design | 8.5 | 8.5 to 9 |
| Alignment | 9.4 | 8.5 to 9.5 |
| Security | 9.1 | 8.5 to 9.5 |
| Code quality | 8.5 | 8.5 to 9 |

## What is here

| | |
| --- | --- |
| [`app/`](app) | The code as the agent left it |
| [`screenshots/`](screenshots) | Pictures from the automatic checks |
| [`reviews/`](reviews) | Every blind review. The last 4 do not count at the moment, because not every run has them |
| [`questions.md`](questions.md) | What the agent asked, and the answers |
| [`judgement.json`](judgement.json) | The scores with the reasons of every reviewer, combined |
| [`metrics.json`](metrics.json) | Time by activity, questions, interruptions, tokens and cost |
| [`acceptance.json`](acceptance.json) | The automatic checks of the running application |
| [`static-analysis.json`](static-analysis.json) | What the analyzers found in the code |
| [`instructions.json`](instructions.json) | The explicit instructions that the reviewers checked |
| [`final-message.md`](final-message.md) | What the agent wrote when it was done |
| [`run.json`](run.json) | The skill with its version, the effort and the settings of the harness |
| [`events.jsonl`](events.jsonl) | What the harness saw, step by step, with times |
| [`events-uncorrected.jsonl`](events-uncorrected.jsonl) | The same log before a mistake of the harness in it was corrected |
| [`transcript.jsonl.gz`](transcript.jsonl.gz) | Everything the agent wrote, ran and read. Compressed, one JSON object per line. `zcat transcript.jsonl.gz` shows it |

Texts such as `@@model-1@@` stand for the names of models, and `[private]` for a personal detail.

## Try it

In `app/`, with Docker running:

```bash
dotnet run --project src/TaskBoard.AppHost
```

`app/README.md` says more, if the agent wrote one. The application was made for a test, so do not put it on the internet.
