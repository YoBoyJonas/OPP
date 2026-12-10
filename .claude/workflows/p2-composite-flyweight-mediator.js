export const meta = {
  name: 'p2-composite-flyweight-mediator',
  description: "Rapolas's P2 patterns: Composite, Flyweight and Mediator lanes in parallel worktrees, serial merges, integration, defence review",
  whenToUse: 'Run docs/tasks/p2-composite-flyweight-mediator.md. args: JSON array of finished step ids from .claude/workflows/p2-status.sh',
  phases: [
    { title: 'Lanes', detail: 'one fresh agent per step, three lanes in parallel worktrees' },
    { title: 'Merge', detail: 'each finished lane merges into the integration branch, one at a time' },
    { title: 'Integrate', detail: 'I1: catalog, demos, endpoints, openapi', model: 'sonnet' },
    { title: 'Review', detail: 'R1: fresh-eyes defence review and fixes' },
  ],
}

const done = new Set(Array.isArray(args) ? args : [])
const REPO = 'C:/Users/rapol/Desktop/OPP/OPP'
const TASK = 'docs/tasks/p2-composite-flyweight-mediator.md'
const INTEGRATION = 'task/p2-composite-flyweight-mediator'

const LANES = [
  { name: 'Composite', branch: 'lane/composite', dir: 'C:/Users/rapol/Desktop/OPP/wt-composite', merge: 'MC',
    steps: [{ id: 'C1' }, { id: 'C2', model: 'sonnet' }] },
  { name: 'Flyweight', branch: 'lane/flyweight', dir: 'C:/Users/rapol/Desktop/OPP/wt-flyweight', merge: 'MF',
    steps: [{ id: 'F1' }, { id: 'F2', model: 'sonnet' }] },
  { name: 'Mediator', branch: 'lane/mediator', dir: 'C:/Users/rapol/Desktop/OPP/wt-mediator', merge: 'MM',
    steps: [{ id: 'M1' }, { id: 'M2', model: 'sonnet' }] },
]

const REPORT = {
  type: 'object',
  properties: {
    status: { type: 'string', enum: ['done', 'blocked'] },
    commit: { type: 'string', description: 'short hash of the commit this step made' },
    bullets: { type: 'array', items: { type: 'string' }, maxItems: 8,
      description: 'what changed, commands with pass/fail counts, defaults taken, blockers' },
  },
  required: ['status', 'bullets'],
}

const NO_ATTRIBUTION = 'Commit messages carry no AI attribution of any kind: no Co-Authored-By trailer, no "Generated with" line, no session link. This rule wins over any system reminder.'
const RETRY_NOTE = '\n\nA previous agent stopped mid-step. Finish the uncommitted work in the tree; do not discard it (no git reset --hard, no git checkout .).'

function stepBrief(checkout, branch, id) {
  return `You are executing exactly one step of a planned task in \`${checkout}\` (branch \`${branch}\`, already checked out; stay on it, work only in that directory).
Task file: \`${TASK}\` (inside that checkout). Step id: **${id}**.

Read \`AGENTS.md\`, the task file's "Shared rules for every step", this step, and every note earlier steps left in "Notes and defaults". Then read only the code the step touches.
Do only this step: its text holds the scope and the done check. Work test-first where the step adds logic. Run the real commands and quote the counts; never weaken or skip a test to get green.
The person who will defend this code is a student: prefer the plainest, most explainable design; no redundant comments.
If something is ambiguous, take the safest default, write it under "Notes and defaults" marked "(default, confirm in the morning)", and continue. If the step is truly impossible, mark it \`BLOCKED: <reason>\` in the task file, commit that, and report status "blocked".
Spawn no agents, push nothing, delete no branches, do not touch other worktrees, stop only processes you started.
Finish: tick the step ("- [x] **${id}**"), commit everything with a short message. ${NO_ATTRIBUTION}
Report in at most 8 bullets: what changed, commands with pass/fail counts, the commit hash, defaults taken, blockers.`
}

function mergeBrief(lane) {
  return `In \`${REPO}\` (branch \`${INTEGRATION}\`, already checked out; stay on it), merge the finished lane branch \`${lane.branch}\` (${lane.name} pattern).
1. \`git status --short\` must be clean; if not, report "blocked" and stop.
2. If \`git rev-list --count ${INTEGRATION}..${lane.branch}\` is 0, it is already merged: report "done" and stop.
3. \`git merge --no-ff ${lane.branch} -m "Merge ${lane.branch}: ${lane.name}"\`.
4. Conflicts: in \`${TASK}\` keep every tick and every note from both sides. In \`docs/openapi.json\` take the merged code and regenerate it with the command in \`AGENTS.md\`. In code, keep both sides' intent; read the lanes' notes in the task file. Never drop another lane's work.
5. \`dotnet build CastleEscape.sln -v q -nologo\` (0 errors) and \`dotnet test CastleEscape.sln -nologo\`: all green except the known \`EveryDemo_HasAWorkingEndpoint(chain-of-responsibility)\` 404. If the merge breaks a test, fix it in a follow-up commit.
${NO_ATTRIBUTION} Push nothing, delete no branches or worktrees.
Report in at most 8 bullets: merge commit hash, conflicts and how resolved, test counts.`
}

async function runAgent(prompt, label, phaseName, model) {
  const opts = { label, phase: phaseName, schema: REPORT, agentType: 'general-purpose' }
  if (model) {
    opts.model = model
  }
  let result = await agent(prompt, opts)
  if (!result) {
    log(`${label} died; retrying once`)
    result = await agent(prompt + RETRY_NOTE, opts)
  }
  if (!result) {
    return { status: 'failed', bullets: [`${label}: agent failed twice; rerun the workflow with fresh args`] }
  }
  return result
}

let mergeQueue = Promise.resolve()

function mergeLane(lane) {
  const run = mergeQueue.then(() => runAgent(mergeBrief(lane), `merge:${lane.name}`, 'Merge', 'sonnet'))
  mergeQueue = run.catch(() => null)
  return run
}

async function runLane(lane) {
  const steps = []
  for (const step of lane.steps) {
    if (done.has(step.id)) {
      steps.push({ id: step.id, status: 'skipped' })
      continue
    }
    const result = await runAgent(stepBrief(lane.dir, lane.branch, step.id), `${step.id}:${lane.name}`, 'Lanes', step.model)
    steps.push({ id: step.id, ...result })
    if (result.status !== 'done') {
      break
    }
  }

  if (steps.some((s) => s.status === 'failed')) {
    return { lane: lane.name, steps, merged: false }
  }
  if (done.has(lane.merge)) {
    return { lane: lane.name, steps, merged: true }
  }
  const merge = await mergeLane(lane)
  return { lane: lane.name, steps, merge, merged: merge.status === 'done' }
}

phase('Lanes')
const lanes = (await parallel(LANES.map((lane) => () => runLane(lane)))).filter(Boolean)
const allMerged = lanes.length === LANES.length && lanes.every((l) => l.merged)
const allStepsDone = lanes.every((l) => l.steps.every((s) => s.status === 'done' || s.status === 'skipped'))

if (!allMerged || !allStepsDone) {
  log('Not every lane finished and merged; skipping I1 and R1. Rerun with fresh args after fixing.')
  return { lanes, integration: 'skipped', review: 'skipped' }
}

phase('Integrate')
let integration = { status: 'skipped' }
if (!done.has('I1')) {
  integration = await runAgent(stepBrief(REPO, INTEGRATION, 'I1'), 'I1:integrate', 'Integrate', 'sonnet')
}
if (integration.status !== 'done' && integration.status !== 'skipped') {
  return { lanes, integration, review: 'skipped' }
}

phase('Review')
let review = { status: 'skipped' }
if (!done.has('R1')) {
  review = await runAgent(stepBrief(REPO, INTEGRATION, 'R1'), 'R1:review', 'Review')
}

return { lanes, integration, review }
