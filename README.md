# C# task board, follow-up, built with nib 0.22.2, vibe flow

One run of the test case [csharp-task-board-follow-up](https://github.com/waagbo/ai-skill-benchmarks/tree/HEAD/benchmarks/csharp-task-board-follow-up) from 2026-12-29. An AI agent wrote the application in [`app/`](app). [All runs](https://github.com/waagbo/ai-skill-benchmarks-results)

![The application](screenshots/board.png)

> It goes on from the application of the run `20261228-210332`.

## Result

| | |
| --- | --- |
| Quality | 90.2 of 100 |
| Efficiency | 38.4 of 100 |
| Checks passed | 34 of 34 |
| Effort level | Extra |
| Agent time | 162 minutes |
| Developer time | 34.6 minutes |
| Interruptions | 5 |
| Questions | 21, the suggestion was right in 81% |
| Cost | 14.01 US dollars |

| Criterion | Score | Lowest and highest review |
| --- | --- | --- |
| Requirements | 9.5 | 9.5 to 9.5 |
| Design | 7.9 | 7.5 to 8.5 |
| Alignment | 9.1 | 9 to 9.5 |
| Security | 9.5 | 9 to 9.5 |
| Code quality | 8.4 | 8 to 8.5 |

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

Texts such as `@@model-1@@` stand for the names of models, and `[private]` for a personal detail.

## Try it

In `app/`, with Docker running:

```bash
dotnet run --project src/TaskBoard.AppHost
```

`app/README.md` says more, if the agent wrote one. The application was made for a test, so do not put it on the internet.
