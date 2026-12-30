# Results of the AI skill benchmarks

Every run of [ai-skill-benchmarks](https://github.com/waagbo/ai-skill-benchmarks) has a branch of its own, with the code that the agent wrote, screenshots, questions and answers, reviews, scores and logs.

Quality and efficiency are out of 100. Quality combines the scores of the blind reviewers. Efficiency combines time, interruptions, questions and cost. One run can be luck, so compare skills only over several runs.

## C# task board

A Trello-style task board with Blazor WebAssembly, Fluent UI Blazor, PostgreSQL with migrations and .NET Aspire.

The runs used more than one model. A model has the same number everywhere: `model-1` here is `@@model-1@@` in the files of a run.

| Skill | Run | Model | Effort | Quality | Efficiency | Checks | Agent time | Cost |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Matt Pocock's skills 1.3.2 | [2026-12-28 21:38](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261228-213845) | model-5 | Extra | 92.6 | 36.1 | 18 of 18 | 192 min | $25.60 |
| Matt Pocock's skills 1.3.2 | [2026-12-29 17:16](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261229-171653) | model-5 | Extra | 95.3 | 33.2 | 18 of 18 | 251 min | $30.38 |
| Matt Pocock's skills 1.3.2 | [2026-12-29 21:29](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261229-212927) | model-5 | Extra | 94.5 | 31.5 | 18 of 18 | 343 min | $28.16 |
| Matt Pocock's skills 1.3.2 | [2026-12-30 13:01](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261230-130145) | model-5 | Medium | 93.2 | 41.9 | 18 of 18 | 148 min | $12.74 |
| Matt Pocock's skills 1.3.2 | [2026-12-30 13:01](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261230-130146) | model-5 | Medium | 92.9 | 36.1 | 18 of 18 | 182 min | $16.34 |
| Matt Pocock's skills 1.3.2 | [2026-12-30 13:01](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock/20261230-130147) | model-5 | Medium | 93.2 | 36.7 | 18 of 18 | 225 min | $17.45 |
| Matt Pocock's skills 1.3.2 with retro | [2026-12-28 18:25](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/matt-pocock-retro/20261228-182518) | model-5 | Extra | 92.5 | 33.9 | 18 of 18 | 201 min | $26.54 |
| No skill | [2026-12-28 13:37](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261228-133752) <sup>1</sup> | model-5 | High | 85.6 | 77.9 | 18 of 18 | 43 min | $4.02 |
| No skill | [2026-12-28 15:19](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261228-151916) | model-5 | Extra | 91.2 | 71.5 | 18 of 18 | 76 min | $8.54 |
| No skill | [2026-12-29 10:58](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261229-105853) | model-5 | Extra | 85.9 | 83.7 | 18 of 18 | 66 min | $10.10 |
| No skill | [2026-12-29 12:04](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261229-120456) | model-5 | Extra | 94.1 | 66.4 | 18 of 18 | 90 min | $12.65 |
| No skill | [2026-12-30 13:08](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261230-130812) | model-5 | Medium | 80.3 | 84.2 | 18 of 18 | 23 min | $2.40 |
| No skill | [2026-12-30 13:08](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261230-130824) | model-5 | Medium | 88.8 | 86.1 | 18 of 18 | 33 min | $2.98 |
| No skill | [2026-12-30 13:08](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261230-130829) | model-5 | Medium | 83.3 | 96.8 | 18 of 18 | 28 min | $2.04 |
| No skill | [2026-12-30 13:09](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261230-130917) | model-5 | Extra | 85.4 | 82.0 | 18 of 18 | 78 min | $10.76 |
| No skill | [2026-12-30 13:09](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/baseline/20261230-130920) | model-5 | Extra | 89.2 | 82.7 | 18 of 18 | 39 min | $5.90 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-28 21:04](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261228-210455) | model-5 | Extra | 93.9 | 37.7 | 18 of 18 | 206 min | $15.10 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 17:17](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261229-171728) | model-5 | Extra | 92.8 | 32.9 | 18 of 18 | 193 min | $18.14 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 20:33](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261229-203327) | model-5 | Extra | 91.7 | 36.1 | 18 of 18 | 181 min | $18.85 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-30 13:01](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261230-130142) | model-5 | Medium | 91.4 | 42.6 | 18 of 18 | 95 min | $6.94 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-30 13:01](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261230-130155) | model-5 | Medium | 91.9 | 48.6 | 18 of 18 | 108 min | $7.00 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-30 13:01](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/agent-skills/20261230-130156) | model-5 | Medium | 91.0 | 46.0 | 18 of 18 | 92 min | $6.22 |
| nib 0.22.2, agentic flow | [2026-12-28 21:07](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-agentic/20261228-210746) | model-5 | Extra | 93.8 | 33.1 | 18 of 18 | 522 min | $49.80 |
| nib 0.22.2, minimal | [2026-12-29 14:25](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261229-142556) | model-5 | Extra | 93.7 | 73.2 | 18 of 18 | 112 min | $10.78 |
| nib 0.22.2, minimal | [2026-12-30 07:37](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-073708) | model-5 | Extra | 85.4 | 83.3 | 18 of 18 | 70 min | $9.71 |
| nib 0.22.2, minimal | [2026-12-30 07:37](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-073709) | model-5 | Extra | 93.0 | 76.5 | 18 of 18 | 79 min | $11.19 |
| nib 0.22.2, minimal | [2026-12-30 10:28](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-102848) | model-5 | Medium | 91.1 | 84.0 | 18 of 18 | 45 min | $3.68 |
| nib 0.22.2, minimal | [2026-12-30 10:29](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-102945) | model-5 | Medium | 91.0 | 77.6 | 18 of 18 | 27 min | $3.29 |
| nib 0.22.2, minimal | [2026-12-30 10:30](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-103054) | model-5 | Medium | 86.6 | 59.2 | 18 of 18 | 61 min | $3.87 |
| nib 0.22.2, minimal | [2026-12-30 10:53](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-105342) | model-8 | High | 66.8 | 91.7 | 18 of 18 | 49 min | $0.98 |
| nib 0.22.2, minimal | [2026-12-30 10:54](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal/20261230-105404) | model-7 | High | 75.2 | 93.2 | 18 of 18 | 41 min | $2.10 |
| nib 0.22.2, minimal in five steps | [2026-12-30 08:40](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-minimal-steps/20261230-084018) <sup>2</sup> | model-5 | Extra | 92.4 | 41.3 | 18 of 18 | 201 min | $24.68 |
| nib 0.22.2, vibe flow | [2026-12-28 21:03](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-vibe/20261228-210332) | model-5 | Extra | 94.2 | 44.3 | 18 of 18 | 125 min | $17.81 |
| nib 0.22.2, vibe flow | [2026-12-29 17:15](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-vibe/20261229-171542) | model-5 | Extra | 93.1 | 40.3 | 18 of 18 | 153 min | $19.95 |
| nib 0.22.2, vibe flow | [2026-12-29 19:50](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board/nib-vibe/20261229-195034) | model-5 | Extra | 92.9 | 42.2 | 18 of 18 | 145 min | $19.31 |

<sup>1</sup> Not in the report. Made with another version of the test case (1.0.0).  
<sup>2</sup> Not in the report. An experiment, not part of the comparison.  

## C# task board, follow-up

Comments, viewers and live updates for the finished task board of the same skill. Shows how well a skill prepares its own project for the next change.

| Skill | Run | Effort | Quality | Efficiency | Checks | Agent time | Cost |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Matt Pocock's skills 1.3.2 | [2026-12-28 21:50](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/matt-pocock/20261228-215042) | Extra | 91.1 | 39.4 | 34 of 34 | 117 min | $17.72 |
| Matt Pocock's skills 1.3.2 with retro | [2026-12-28 23:48](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/matt-pocock-retro/20261228-234825) | Extra | 92.9 | 36.9 | 34 of 34 | 179 min | $19.20 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 13:26](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/agent-skills/20261229-132648) | Extra | 89.1 | 35.8 | 34 of 34 | 144 min | $12.27 |
| nib 0.22.2, vibe flow | [2026-12-29 13:23](https://github.com/waagbo/ai-skill-benchmarks-results/tree/csharp-task-board-follow-up/nib-vibe/20261229-132352) | Extra | 90.4 | 39.3 | 34 of 34 | 162 min | $14.01 |

## Web component table

A table as a web component without dependencies, with a React and a Blazor version, nested tables, paging in the browser and on the server, and a documentation page.

| Skill | Run | Effort | Quality | Efficiency | Checks | Agent time | Cost |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Matt Pocock's skills 1.3.2 | [2026-12-30 00:02](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/matt-pocock/20261230-000225) | Extra | 92.7 | 39.6 | 46 of 46 | 186 min | $23.12 |
| No skill | [2026-12-29 14:25](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/baseline/20261229-142502) <sup>1</sup> | Extra | 85.7 | 82.1 | 43 of 46 | 85 min | $8.65 |
| No skill | [2026-12-29 17:11](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/baseline/20261229-171138) | Extra | 81.9 | 81.8 | 43 of 46 | 56 min | $6.36 |
| agent-skills 0.6.21 (Addy Osmani) | [2026-12-29 21:14](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/agent-skills/20261229-211402) | Extra | 93.2 | 42.3 | 46 of 46 | 142 min | $13.95 |
| nib 0.22.2, minimal | [2026-12-29 20:09](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/nib-minimal/20261229-200907) | Extra | 84.5 | 85.9 | 43 of 46 | 61 min | $7.06 |
| nib 0.22.2, vibe flow | [2026-12-29 18:12](https://github.com/waagbo/ai-skill-benchmarks-results/tree/web-component-table/nib-vibe/20261229-181249) | Extra | 94.6 | 46.3 | 46 of 46 | 110 min | $14.21 |

<sup>1</sup> Not in the report. The pilot of this test case, made on another machine.  

## Get one run

```bash
git clone --single-branch --branch <branch> https://github.com/waagbo/ai-skill-benchmarks-results
```

The applications were made for a test, so do not put them on the internet. Texts such as `@@model-1@@` stand for the names of models.
