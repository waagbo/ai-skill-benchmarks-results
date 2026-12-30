# Results of the AI skill benchmarks

Every run of [ai-skill-benchmarks](https://github.com/waagbo/ai-skill-benchmarks) has a branch of its own, with the code that the agent wrote, screenshots, questions and answers, reviews, scores and logs.

Quality and efficiency are out of 100. Quality combines the scores of the blind reviewers. Efficiency combines time, interruptions, questions and cost. One run can be luck, so compare skills only over several runs.

## C# task board

A Trello-style task board with Blazor WebAssembly, Fluent UI Blazor, PostgreSQL with migrations and .NET Aspire.

| Skill | Run | Effort | Quality | Efficiency | Checks | Agent time | Cost |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Matt Pocock's skills 1.3.2 | [2026-12-28 21:38](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261228-213845) | Extra | 91.2 | 35.5 | 18 of 18 | 192 min | $25.60 |
| Matt Pocock's skills 1.3.2 | [2026-12-29 17:16](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261229-171653) | Extra | 94.3 | 32.7 | 18 of 18 | 251 min | $30.38 |
| Matt Pocock's skills 1.3.2 | [2026-12-29 21:29](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261229-212927) | Extra | 91.1 | 30.9 | 18 of 18 | 343 min | $28.16 |
| Matt Pocock's skills 1.3.2 with retro | [2026-12-28 18:25](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock-retro/20261228-182518) | Extra | 91.2 | 33.4 | 18 of 18 | 201 min | $26.54 |
| No skill | [2026-12-28 13:37](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261228-133752) <sup>1</sup> | High | 81.9 | 78.4 | 18 of 18 | 43 min | $4.02 |
| No skill | [2026-12-28 15:19](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261228-151916) | Extra | 89.3 | 71.4 | 18 of 18 | 76 min | $8.54 |
| No skill | [2026-12-29 10:58](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261229-105853) | Extra | 86.2 | 83.3 | 18 of 18 | 66 min | $10.10 |
| No skill | [2026-12-29 12:04](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261229-120456) | Extra | 91.5 | 66.0 | 18 of 18 | 90 min | $12.65 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-28 21:04](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261228-210455) | Extra | 91.1 | 37.2 | 18 of 18 | 206 min | $15.10 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 17:17](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261229-171728) | Extra | 89.2 | 32.3 | 18 of 18 | 193 min | $18.14 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 20:33](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261229-203327) | Extra | 87.0 | 35.7 | 18 of 18 | 181 min | $18.85 |
| nib 0.22.2, agentic flow | [2026-12-28 21:07](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-agentic/20261228-210746) | Extra | 91.9 | 32.3 | 18 of 18 | 522 min | $49.80 |
| nib 0.22.2, minimal | [2026-12-29 14:25](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261229-142556) | Extra | 92.4 | 72.9 | 18 of 18 | 112 min | $10.78 |
| nib 0.22.2, minimal | [2026-12-30 07:37](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-073708) | Extra | 85.3 | 82.9 | 18 of 18 | 70 min | $9.71 |
| nib 0.22.2, minimal | [2026-12-30 07:37](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-073709) <sup>2</sup> | Extra | 92.8 | 76.2 | 18 of 18 | 79 min | $11.19 |
| nib 0.22.2, vibe flow | [2026-12-28 21:03](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-vibe/20261228-210332) | Extra | 93.0 | 43.6 | 18 of 18 | 125 min | $17.81 |
| nib 0.22.2, vibe flow | [2026-12-29 17:15](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-vibe/20261229-171542) | Extra | 90.8 | 39.7 | 18 of 18 | 153 min | $19.95 |
| nib 0.22.2, vibe flow | [2026-12-29 19:50](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-vibe/20261229-195034) | Extra | 89.7 | 41.7 | 18 of 18 | 145 min | $19.31 |

<sup>1</sup> Not in the report. Made with another version of the test case (1.0.0).  
<sup>2</sup> Not in the report. Reviewed with other criteria, checks or reviewer settings, or not by every reviewer yet.  

## C# task board, follow-up

Comments, viewers and live updates for the finished task board of the same skill. Shows how well a skill prepares its own project for the next change.

| Skill | Run | Effort | Quality | Efficiency | Checks | Agent time | Cost |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Matt Pocock's skills 1.3.2 | [2026-12-28 21:50](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/matt-pocock/20261228-215042) | Extra | 89.2 | 38.4 | 34 of 34 | 117 min | $17.72 |
| Matt Pocock's skills 1.3.2 with retro | [2026-12-28 23:48](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/matt-pocock-retro/20261228-234825) | Extra | 90.9 | 36.0 | 34 of 34 | 179 min | $19.20 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 13:26](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/agent-skills/20261229-132648) | Extra | 85.6 | 35.0 | 34 of 34 | 144 min | $12.27 |
| nib 0.22.2, vibe flow | [2026-12-29 13:23](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/nib-vibe/20261229-132352) | Extra | 89.4 | 38.4 | 34 of 34 | 162 min | $14.01 |

## Web component table

A table as a web component without dependencies, with a React and a Blazor version, nested tables, paging in the browser and on the server, and a documentation page.

| Skill | Run | Effort | Quality | Efficiency | Checks | Agent time | Cost |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Matt Pocock's skills 1.3.2 | [2026-12-30 00:02](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/matt-pocock/20261230-000225) | Extra | 89.5 | 38.9 | 46 of 46 | 186 min | $23.12 |
| No skill | [2026-12-29 14:25](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/baseline/20261229-142502) <sup>1</sup> | Extra | 85.0 | 81.6 | 43 of 46 | 85 min | $8.65 |
| No skill | [2026-12-29 17:11](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/baseline/20261229-171138) | Extra | 82.0 | 81.4 | 43 of 46 | 56 min | $6.36 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 21:14](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/agent-skills/20261229-211402) | Extra | 89.8 | 41.4 | 46 of 46 | 142 min | $13.95 |
| nib 0.22.2, minimal | [2026-12-29 20:09](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/nib-minimal/20261229-200907) | Extra | 83.7 | 85.4 | 43 of 46 | 61 min | $7.06 |
| nib 0.22.2, vibe flow | [2026-12-29 18:12](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/nib-vibe/20261229-181249) | Extra | 92.6 | 45.8 | 46 of 46 | 110 min | $14.21 |

<sup>1</sup> Not in the report. The pilot of this test case, made on another machine.  

## Get one run

```bash
git clone --single-branch --branch <branch> https://github.com/waagbo/ai-skill-benchmarks-results
```

The applications were made for a test, so do not put them on the internet. Texts such as `@@model-1@@` stand for the names of models.
