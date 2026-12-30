# C# task board, built without a skill

One run of the test case [csharp-task-board](https://github.com/waagbo/ai-skill-benchmarks/tree/HEAD/benchmarks/csharp-task-board) from 2026-12-28. An AI agent wrote the application in [`app/`](app). [All runs](https://github.com/waagbo/ai-skill-benchmarks-results)

![The application](screenshots/board.png)

> This run is not in the report. Made with another version of the test case (1.0.0).

## Result

| | |
| --- | --- |
| Quality | 81.9 of 100 |
| Efficiency | 78.4 of 100 |
| Checks passed | 18 of 18 |
| Effort level | High |
| Agent time | 43 minutes |
| Developer time | 3.4 minutes |
| Interruptions | 1 |
| Questions | 3, the suggestion was right in 33% |
| Cost | 4.02 US dollars |

| Criterion | Score | Lowest and highest review |
| --- | --- | --- |
| Requirements | 9.5 | 9 to 9.5 |
| Design | 9.2 | 9 to 9.5 |
| Alignment | 5.3 | 5 to 6 |
| Security | 8.5 | 8.5 to 8.5 |
| Code quality | 8.5 | 8 to 8.5 |

## What is here

| | |
| --- | --- |
| [`app/`](app) | The code as the agent left it |
| [`screenshots/`](screenshots) | Pictures from the automatic checks |
| [`reviews/`](reviews) | Every blind review |
| [`questions.md`](questions.md) | What the agent asked, and the answers |
| [`judgement.json`](judgement.json) | The scores with the reasons of every reviewer, combined |
| [`metrics.json`](metrics.json) | Time by activity, questions, interruptions, tokens and cost |
| [`acceptance.json`](acceptance.json) | The automatic checks of the running application |
| [`static-analysis.json`](static-analysis.json) | What the analyzers found in the code |
| [`instructions.json`](instructions.json) | The explicit instructions that the reviewers checked |
| [`final-message.md`](final-message.md) | What the agent wrote when it was done |
| [`run.json`](run.json) | The skill with its version, the effort and the settings of the harness |
| [`events.jsonl`](events.jsonl) | What the harness saw, step by step, with times |
| [`transcript.jsonl.gz`](transcript.jsonl.gz) | Everything the agent wrote, ran and read. Compressed, one JSON object per line. `zcat transcript.jsonl.gz` shows it |

Texts such as `@@model-1@@` stand for the names of models, and `[private]` for a personal detail.

## Try it

In `app/`, with Docker running:

```bash
dotnet run --project src/TaskBoard.AppHost
```

`app/README.md` says more, if the agent wrote one. The application was made for a test, so do not put it on the internet.
