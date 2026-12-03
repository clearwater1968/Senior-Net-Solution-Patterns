<!--
Pattern note template. Copy to docs/patterns/NN-name.md (for example 03-strategy.md),
replace every <placeholder>, and delete these comments.
Limits: about 60 lines in total (about 1.5 screens, 10 minutes to read),
one code snippet of at most 15 lines, and three to five interview questions.
Use OrderFlow nouns and GLOSSARY.md terms. Shape reference: PLANNING-BRIEF.md section 5.
-->

# NN · <Pattern name>

**Category:** <Composition and configuration | Application flow and structure | Domain and data | Integration and reliability> · **Demo:** [`demos/NN-name/`](../../demos/NN-name/) · **Guide:** [<Guide section>](../../PATTERN-GUIDE.md#<guide-section>)

<!-- Category: the pattern's category in dotnet-senior-patterns.md.
     Guide: replace <guide-section> with the anchor of the PATTERN-GUIDE.md section that holds this pattern's rows,
     for example #business-rules--data. -->

## In one sentence
<The elevator answer: what the pattern does and why, in one sentence.>

## The problem
<A concrete OrderFlow scenario: what goes wrong without the pattern, and how it shows up (or silently doesn't).>

## How it looks in .NET
- <The key types and APIs.>
- <Where the code lives in this repo: the demo's main files and the `// PATTERN:` lines.>

<!-- One snippet, at most 15 lines, showing the core of the pattern. The demo holds everything else. -->
```csharp
// <core of the pattern>
```

## Trade-offs
- <What it costs: complexity, performance, operations.>
- <When an alternative is better.>

## When NOT to use it
- <A situation where the pattern adds cost without benefit, and what to do instead.>

## Junior vs senior vs architect view
<!-- Link the junior pattern this grows out of, if any (PLANNING-BRIEF.md section 5).
     Anchors are the section headings of 00-prerequisites.md (issue #22), for example
     #singleton-and-why-di-replaces-it. That file does not exist yet: M0 issue 2 creates it. -->
- **Junior:** <what a junior does>. Grows out of [<Junior pattern>](00-prerequisites.md#singleton-and-why-di-replaces-it).
- **Senior:** <how a senior understands and applies it>.
- **Architect:** <where it sits in the bigger system>.

## Interview questions
<!-- Three to five questions, each with a short model answer. -->
1. **<Question?>** <Short model answer.>
2. **<Question?>** <Short model answer.>
3. **<Question?>** <Short model answer.>

## Proof in this repo
`ProofTests.Without_<pattern>_<bad outcome>` and `ProofTests.With_<pattern>_<good outcome>` <what they run, and what each one shows: the problem without the pattern, the fix with it>.

<!-- Where a naive version makes no sense (for example the #9 architecture test), name the single test
     and say what it checks: it fails if the pattern is removed. If the issue sets another shape
     (for example #17's two proof pairs), list each test. -->

## Learn more
<!-- Links from dotnet-senior-patterns.md, plus any found during the work. -->
- [<Title>](<https://link copied from dotnet-senior-patterns.md>)
