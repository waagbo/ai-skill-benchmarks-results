# C# task board, built with Matt Pocock's skills 1.3.2

One run of the test case [csharp-task-board](https://github.com/waagbo/ai-skill-benchmarks/tree/HEAD/benchmarks/csharp-task-board) from 2026-12-28. An AI agent wrote the application in [`app/`](app). [All runs](https://github.com/waagbo/ai-skill-benchmarks-results)

![The application](screenshots/board.png)

> It shares its application with the run `20261228-182518`, which has one more step at the end. The transcript is there too.

## Result

| | |
| --- | --- |
| Quality | 90.9 of 100 |
| Efficiency | 35.5 of 100 |
| Checks passed | 18 of 18 |
| Effort level | Extra |
| Agent time | 192 minutes |
| Developer time | 35.7 minutes |
| Interruptions | 9 |
| Questions | 25, the suggestion was right in 60% |
| Cost | 25.60 US dollars |

| Criterion | Score | Lowest and highest review |
| --- | --- | --- |
| Requirements | 10.0 | 10 to 10 |
| Design | 8.8 | 8.5 to 9 |
| Alignment | 9.0 | 8.5 to 9.5 |
| Security | 8.7 | 8.5 to 9 |
| Code quality | 8.8 | 8.5 to 9 |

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
