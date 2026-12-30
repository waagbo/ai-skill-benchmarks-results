# Text order does not follow the format language

An application can set the **Format language** for numbers and dates, but text always sorts in the same **Text order**, as in English. A **Browser source** and a **Server source** must give the same rows in the same order, and one rule means application servers do not have to match the sorting rules of every language.

## Considered Options

Sorting by the rules of the **Format language**, which users of that language would expect.

## Consequences

With Norwegian formats, Å still sorts with A instead of after Z. Every **Server source** has to apply the same **Text order**.
