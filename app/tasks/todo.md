# Data table V1: tasks

Details, acceptance criteria and dependencies: `tasks/plan.md`.

## Phase 1: The whole chain, thin
- [x] 1. Toolchain and a minimal `<data-table>`
- [x] 2. Demo server and plain HTML demo
- [x] 3. Thin React package and demo
- [x] 4. Thin Blazor package and demo
- [x] Checkpoint 1: clean clone builds and starts; three demos show the orders

## Phase 2: Rows in the browser
- [x] 5. Query state
- [x] 6. Column types and the look of the reference
- [x] 7. Sorting
- [x] 8. Paging
- [x] 9. Large pages
- [x] 10. Search
- [x] 11. Filter rules
- [x] 12. Filter panels
- [x] 13. Active filter chips
- [x] 14. Nested tables
- [x] 15. Theme
- [x] Checkpoint 2: features 1–7 in three demos; performance limits

## Phase 3: Rows from the server
- [x] 16. Server source in the component
- [x] 17. C# query engine and endpoint
- [x] 18. Server source in the HTML and React demos
- [x] 19. Parity
- [x] Checkpoint 3: parity passes

## Phase 4: Adapters
- [x] 20. React package, whole API
- [x] 21. Blazor data: rows, query and provider
- [x] 22. Blazor package, remaining parameters
- [x] 23. Packages in fresh projects
- [x] Checkpoint 4: packages work outside the repository

## Phase 5: Documentation and final checks
- [x] 24. Documentation page
- [x] 25. Accessibility and keyboard
- [x] 26. Performance suite
- [x] 27. Final check
- [x] Checkpoint 5: done

Left for the product owner: SPEC.md says versions are pinned by lockfiles. npm has one; the .NET projects
don't, because their lockfiles would contain versions that come with the installed SDK and be rewritten by
another one, leaving `git status` changed.
