# C# task board, built with agent-skills 0.6.21 (Addy Osmani)

One run of the test case [csharp-task-board](https://github.com/waagbo/ai-skill-benchmarks/tree/HEAD/benchmarks/csharp-task-board) from 2026-12-30. An AI agent wrote the application in [`app/`](app). [All runs](https://github.com/waagbo/ai-skill-benchmarks-results)

![The application](screenshots/board.png)

## Result

| | |
| --- | --- |
| Quality | 91.0 of 100 |
| Efficiency | 46.0 of 100 |
| Checks passed | 18 of 18 |
| Effort level | Medium |
| Agent time | 92 minutes |
| Developer time | 40.2 minutes |
| Interruptions | 5 |
| Questions | 5, the suggestion was right in 50% |
| Cost | 6.22 US dollars |

| Criterion | Score | Lowest and highest review |
| --- | --- | --- |
| Requirements | 10.0 | 9.5 to 10 |
| Design | 8.8 | 8.5 to 9 |
| Alignment | 9.7 | 9.5 to 10 |
| Security | 7.6 | 7.5 to 8 |
| Code quality | 8.6 | 8.5 to 9 |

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
