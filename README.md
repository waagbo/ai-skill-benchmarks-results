# Web component table, built with nib 0.22.2, minimal

One run of the test case [web-component-table](https://github.com/waagbo/ai-skill-benchmarks/tree/HEAD/benchmarks/web-component-table) from 2026-12-29. An AI agent wrote the application in [`app/`](app). [All runs](https://github.com/waagbo/ai-skill-benchmarks-results)

![The application](screenshots/documentation.png)

## Result

| | |
| --- | --- |
| Quality | 84.5 of 100 |
| Efficiency | 85.9 of 100 |
| Checks passed | 43 of 46 |
| Effort level | Extra |
| Agent time | 61 minutes |
| Developer time | 2.6 minutes |
| Interruptions | 1 |
| Questions | 3, the suggestion was right in 100% |
| Cost | 7.06 US dollars |

| Criterion | Score | Lowest and highest review |
| --- | --- | --- |
| Requirements | 7.7 | 7.5 to 8 |
| Design | 9.0 | 9 to 9.5 |
| Alignment | 9.4 | 8.5 to 10 |
| Security | 8.4 | 8 to 9 |
| Code quality | 9.0 | 9 to 9.5 |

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

In `app/`:

```bash
npm start
```

`app/README.md` says more, if the agent wrote one. The application was made for a test, so do not put it on the internet.
