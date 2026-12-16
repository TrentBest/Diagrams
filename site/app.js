const $ = (id) => document.getElementById(id);
const NS = "http://www.w3.org/2000/svg";
const state = { document: null, build: null, machineIndex: 0, selected: null, diagnostics: [] };

const beats = [
  ["ARRIVAL / 01","Welcome to the Observatory.","Here, diagrams are instruments. Every verified connection must lead back to source."],
  ["PURPOSE / 02","A picture is not proof.","Diagrams extracts supported finite-state-machine declarations from pinned C# source. It does not execute the consumer or invent missing structure."],
  ["COMPOSITION / 03","One Workshop. Clear boundaries.","Diagrams owns FSM extraction. GUI owns generic semantic contracts. StoryBuilder owns the visitor journey. Evidence stays with the repository that produces it."],
  ["PROOF / 04","Follow every edge to its origin.","Select a machine element or diagnostic. Inspect its exact source span, source revision, and evidence classification."],
  ["HANDOFF / 05","The instrument is yours.","Choose a machine, follow a state or transition, and open the exact source evidence behind each claim."]
];
let beatIndex = 0;
let arrivalReturnFocus = null;
const arrivalBackground = [...document.querySelectorAll(".masthead, main, body > footer")];

function setArrivalBackgroundInert(inert) {
  arrivalBackground.forEach((element) => {
    element.inert = inert;
    if (inert) element.setAttribute("aria-hidden", "true");
    else element.removeAttribute("aria-hidden");
  });
}
function arrivalFocusableElements() {
  return [...$("arrival").querySelectorAll('button:not([disabled]), a[href], [tabindex]:not([tabindex="-1"])')]
    .filter((element) => !element.hidden && element.getAttribute("aria-hidden") !== "true");
}
function showArrival(index = 0) {
  const dialog = $("arrival");
  const opening = dialog.hidden;
  if (opening) {
    arrivalReturnFocus = document.activeElement;
    dialog.hidden = false;
    setArrivalBackgroundInert(true);
  }
  beatIndex = index;
  $("arrival-kicker").textContent = beats[index][0];
  $("arrival-title").textContent = beats[index][1];
  $("arrival-copy").textContent = beats[index][2];
  $("arrival-progress").style.width = ((index + 1) / beats.length * 100) + "%";
  $("next-arrival").textContent = index === beats.length - 1 ? "Enter observatory →" : "Continue →";
  if (opening) $("skip-arrival").focus();
}
function closeArrival() {
  const dialog = $("arrival");
  if (dialog.hidden) return;
  dialog.hidden = true;
  setArrivalBackgroundInert(false);
  const fallback = $("machine-list").querySelector("button") || $("graph-stage");
  const target = arrivalReturnFocus && arrivalReturnFocus !== document.body && arrivalReturnFocus.isConnected
    ? arrivalReturnFocus
    : fallback;
  arrivalReturnFocus = null;
  target.focus();
}
$("next-arrival").addEventListener("click", () => beatIndex === beats.length - 1 ? closeArrival() : showArrival(beatIndex + 1));
$("skip-arrival").addEventListener("click", closeArrival);
$("explore-now").addEventListener("click", closeArrival);
document.addEventListener("keydown", (event) => {
  const dialog = $("arrival");
  if (dialog.hidden) return;
  if (event.key === "Escape") {
    event.preventDefault();
    closeArrival();
    return;
  }
  if (event.key !== "Tab") return;
  const focusable = arrivalFocusableElements();
  if (!focusable.length) {
    event.preventDefault();
    return;
  }
  const first = focusable[0], last = focusable[focusable.length - 1];
  if (!focusable.includes(document.activeElement)) {
    event.preventDefault();
    (event.shiftKey ? last : first).focus();
  } else if (event.shiftKey && document.activeElement === first) {
    event.preventDefault();
    last.focus();
  } else if (!event.shiftKey && document.activeElement === last) {
    event.preventDefault();
    first.focus();
  }
});
$("replay-arrival").addEventListener("click", () => showArrival(0));
$("replay-small").addEventListener("click", () => showArrival(0));
showArrival(0);

function textElement(tag, text, className) {
  const el = document.createElement(tag);
  if (className) el.className = className;
  el.textContent = text ?? "";
  return el;
}
function svgElement(tag, attrs = {}) {
  const el = document.createElementNS(NS, tag);
  for (const [key, value] of Object.entries(attrs)) el.setAttribute(key, String(value));
  return el;
}
function shaShort(value) { return value ? value.slice(0, 12) : "unavailable"; }
function sourceLink(span) {
  const repo = state.document?.SourceRepository;
  const sha = span?.SourceSha || state.document?.SourceSha;
  const file = span?.File;
  if (!repo || !sha || !file) return null;
  const path = file.split("/").map(encodeURIComponent).join("/");
  const line = span.StartLine ? "#L" + span.StartLine : "";
  return "https://github.com/" + repo + "/blob/" + sha + "/" + path + line;
}
function renderSpan(container, span) {
  if (!span) { container.append(textElement("p", "No source span was captured for this item.", "detail-text")); return; }
  const line = span.StartLine ? "L" + span.StartLine + ":" + (span.StartColumn || 1) + (span.EndLine ? " – L" + span.EndLine + ":" + (span.EndColumn || 1) : "") : "Location unavailable";
  container.append(textElement("div", (span.File || "Unknown file") + " · " + line, "detail-meta"));
  const link = sourceLink(span);
  if (link) {
    const a = textElement("a", "Open exact source ↗", "source-link");
    a.href = link; a.target = "_blank"; a.rel = "noreferrer";
    container.append(a);
  }
}
function showDetail(title, subtitle, span, description) {
  const host = $("detail-content"); host.replaceChildren();
  host.append(textElement("h3", title, "detail-title"));
  if (subtitle) host.append(textElement("div", subtitle, "detail-meta"));
  if (description) host.append(textElement("p", description, "detail-text"));
  renderSpan(host, span);
}
function currentMachine() { return state.document?.Machines?.[state.machineIndex]; }
function renderMachines() {
  const host = $("machine-list"); host.replaceChildren();
  const machines = state.document?.Machines || [];
  $("machine-count").textContent = String(machines.length).padStart(2, "0");
  machines.forEach((machine, index) => {
    const b = textElement("button", machine.Name || "Unnamed machine", "machine-button");
    b.type = "button"; b.setAttribute("aria-pressed", index === state.machineIndex ? "true" : "false");
    b.append(textElement("small", (machine.RuntimeBackend || "backend unknown") + " · " + (machine.States?.length || 0) + " states"));
    b.addEventListener("click", () => { state.machineIndex = index; state.selected = null; renderMachines(); renderMachine(); });
    host.append(b);
  });
  if (!machines.length) host.append(textElement("p", "No supported machines were extracted from this source snapshot.", "empty-note"));
}
function renderDiagnostics() {
  const all = state.document?.Diagnostics || [];
  const diagnostics = all;
  state.diagnostics = diagnostics;
  $("diagnostic-count").textContent = String(diagnostics.length);
  const host = $("diagnostic-list"); host.replaceChildren();
  if (!diagnostics.length) { host.append(textElement("p", "No unresolved diagnostics were emitted.", "empty-note")); return; }
  diagnostics.forEach((d, i) => {
    const b = textElement("button", (d.Code || "Diagnostic") + " — " + (d.Message || ""), "diagnostic-button");
    b.type = "button"; b.append(textElement("small", (d.Severity || "warning").toUpperCase() + " · " + (d.Source?.File || "source location unavailable")));
    b.addEventListener("click", () => showDetail(d.Code || "Diagnostic", d.Severity || "warning", d.Source, d.Message || "Unresolved source evidence."));
    host.append(b);
  });
}
function renderTransitionList(transitions, states) {
  const host = $("transition-list"); host.replaceChildren();
  if (!transitions.length) return;
  host.append(textElement("div", "TRANSITIONS / " + transitions.length, "eyebrow"));
  const knownStates = new Set(states.map(item => item.Name));
  transitions.forEach((t) => {
    const from = t.IsAnyState ? "ANY" : (t.From || "unresolved");
    const to = t.To || "unresolved";
    const resolved = Boolean(t.To) && knownStates.has(t.To) && (Boolean(t.IsAnyState) || (Boolean(t.From) && knownStates.has(t.From)));
    const b = textElement("button", from + "  →  " + to, "transition-button" + (resolved ? "" : " unresolved-transition"));
    b.type = "button";
    b.addEventListener("click", () => showDetail("Transition " + from + " → " + to, resolved ? "TRANSITION EVIDENCE" : "UNRESOLVED TRANSITION", t.Source, t.Condition?.Text || "No condition text captured."));
    host.append(b);
  });
}

function renderMachine() {
  const m = currentMachine();
  const stage = $("graph-stage"); stage.replaceChildren();
  if (!m) {
    $("machine-title").textContent = "No extracted machines";
    $("machine-subtitle").textContent = "The source snapshot contains no supported FSM definition.";
    $("backend-tag").textContent = "NO GRAPH";
    stage.append(textElement("div", "No machine graph is available. Inspect the diagnostic ledger for unsupported or unresolved source constructs.", "graph-placeholder"));
    renderDiagnostics();
    showDetail("No machine selected", "No source-derived graph", null, "The extractor did not emit a supported machine in this source snapshot.");
    return;
  }
  $("machine-title").textContent = m.Name || "Unnamed machine";
  $("machine-subtitle").textContent = "Rate " + (m.ProcessRate ?? "—") + " · Group " + (m.ProcessingGroup || "—") + " · " + (m.States?.length || 0) + " declared states";
  $("backend-tag").textContent = m.RuntimeBackend || "BACKEND UNKNOWN";
  renderGraph(m, stage);
  renderDiagnostics();
  if (!state.selected) showDetail(m.Name || "Machine", "SOURCE-DERIVED MACHINE · " + (m.RuntimeBackend || "backend unknown"), m.Source, "Initial state: " + (m.InitialState || "unresolved / not declared") + ". Processing group: " + (m.ProcessingGroup || "unknown") + ".");
}
function renderGraph(machine, stage) {
  const states = machine.States || [];
  const transitions = machine.Transitions || [];
  if (!states.length) {
    stage.append(textElement("div", "No literal states were resolved. The machine remains in the evidence ledger; unresolved declarations are not fabricated into graph nodes.", "graph-placeholder"));
    renderTransitionList(transitions, states);
    return;
  }
  const cols = Math.min(4, Math.max(1, states.length));
  const rows = Math.ceil(states.length / cols);
  const width = Math.max(620, cols * 205 + 80), height = Math.max(330, rows * 132 + 105);
  const svg = svgElement("svg", {viewBox:"0 0 " + width + " " + height, role:"group", "aria-label":"Extracted finite-state machine graph"});
  const defs = svgElement("defs");
  const marker = svgElement("marker",{id:"arrow",viewBox:"0 0 10 10",refX:"8",refY:"5",markerWidth:"6",markerHeight:"6",orient:"auto-start-reverse"});
  marker.append(svgElement("path",{d:"M 0 0 L 10 5 L 0 10 z",fill:"#70aab9"})); defs.append(marker); svg.append(defs);
  const pos = new Map();
  states.forEach((s,i)=>pos.set(s.Name,{x:50+(i%cols)*205,y:42+Math.floor(i/cols)*132}));
  const edgeLayer = svgElement("g");
  transitions.forEach((t,i)=>{
    const from = t.IsAnyState ? null : pos.get(t.From);
    const to = pos.get(t.To);
    if (!to || (!from && !t.IsAnyState)) return;
    let sx,sy;
    if (t.IsAnyState) {
      sx=25; sy=25;
    } else { sx=from.x+150; sy=from.y+42; }
    const ex=to.x, ey=to.y+42;
    const curve = Math.max(36,Math.abs(ex-sx)*.25);
    const transitionLabel="Transition "+(t.From||"ANY")+" → "+(t.To||"unresolved)";
    const path=svgElement("path",{d:"M "+sx+" "+sy+" C "+(sx+curve)+" "+sy+" "+(ex-curve)+" "+ey+" "+ex+" "+ey,class:"graph-edge", "marker-end":"url(#arrow)",tabindex:"0",role:"button","aria-label":transitionLabel});
    const inspectTransition=()=>showDetail(transitionLabel,"RESOLVED TRANSITION",t.Source,t.Condition?.Text||"No condition text captured.");
    path.addEventListener("click",inspectTransition);
    path.addEventListener("keydown",event=>{if(event.key==="Enter"||event.key===" "){event.preventDefault();inspectTransition();}});
    edgeLayer.append(path);
    if(t.IsAnyState){const g=svgElement("g",{class:"any-origin"});g.append(svgElement("circle",{cx:25,cy:25,r:15}));const tx=svgElement("text",{x:25,y:28,"text-anchor":"middle"});tx.textContent="ANY";g.append(tx);edgeLayer.append(g);}
  });
  svg.append(edgeLayer);
  states.forEach((s,i)=>{
    const p=pos.get(s.Name), initial=s.Name===machine.InitialState;
    const g=svgElement("g",{class:"graph-node"+(initial?" initial":"") ,tabindex:"0",role:"button","aria-pressed":"false","aria-label":"State "+s.Name});
    g.append(svgElement("rect",{x:p.x,y:p.y,width:150,height:84}));
    const kicker=svgElement("text",{x:p.x+12,y:p.y+20,class:"node-kicker"});kicker.textContent=initial?"INITIAL STATE":"DECLARED STATE";g.append(kicker);
    const label=svgElement("text",{x:p.x+12,y:p.y+48});label.textContent=s.Name;g.append(label);
    const sub=svgElement("text",{x:p.x+12,y:p.y+67,class:"node-kicker"});sub.textContent="SOURCE LINKED";g.append(sub);
    const select=()=>{state.selected=s.Name;document.querySelectorAll(".graph-node").forEach(n=>{n.classList.remove("selected");n.setAttribute("aria-pressed","false");});g.classList.add("selected");g.setAttribute("aria-pressed","true");showDetail(s.Name,initial?"INITIAL STATE · SOURCE-DERIVED":"DECLARED STATE · SOURCE-DERIVED",s.Source,"Callbacks are captured as inert source expressions; they are not executed by the extractor.");};
    g.addEventListener("click",select);g.addEventListener("keydown",e=>{if(e.key==="Enter"||e.key===" "){e.preventDefault();select();}});
    svg.append(g);
  });
  stage.append(svg);
  renderTransitionList(transitions, states);
  if(transitions.some(t=>!t.To||(!t.IsAnyState&&!t.From)||!pos.has(t.To)||(!t.IsAnyState&&!pos.has(t.From)))) {
    stage.append(textElement("p","Some transitions have unresolved endpoints. They remain in the diagnostic ledger and are not drawn as verified edges.","empty-note"));
  }
}
async function loadEvidence() {
  try {
    const [graphResponse, buildResponse] = await Promise.all([fetch("./data/fsm-graphs.json"),fetch("./data/build.json")]);
    if (!graphResponse.ok || !buildResponse.ok) throw new Error("Validated source artifacts are not available in this preview.");
    const graph = await graphResponse.json();
    const build = await buildResponse.json();
    const validSha = (value) => typeof value === "string" && /^[0-9a-f]{40}$/i.test(value);
    if (!Array.isArray(graph.Machines) || !Array.isArray(graph.Diagnostics) ||
        !validSha(build.sourceSha) || !validSha(build.consumerSourceSha) || !validSha(build.apiContractSha) ||
        graph.SourceRepository !== build.consumerRepository ||
        graph.SourceSha !== build.consumerSourceSha ||
        graph.ApiContractRepository !== build.apiContractRepository ||
        graph.ApiContractSha !== build.apiContractSha ||
        graph.Machines.length !== build.machineCount ||
        graph.Diagnostics.length !== build.diagnosticCount) {
      throw new Error("Graph data and build provenance do not describe the same validated source snapshot.");
    }
    state.document = graph;
    state.build = build;
    $("source-sha").textContent=shaShort(state.build.sourceSha);
    $("source-link").href="https://github.com/"+state.build.repository+"/tree/"+state.build.sourceSha;
    $("consumer-sha").textContent=shaShort(state.build.consumerSourceSha);
    $("consumer-link").href="https://github.com/"+state.build.consumerRepository+"/tree/"+state.build.consumerSourceSha;
    $("api-sha").textContent=shaShort(state.build.apiContractSha);
    $("api-link").href="https://github.com/"+state.build.apiContractRepository+"/tree/"+state.build.apiContractSha;
    $("validation-state").textContent="VERIFIED · RUN #" + state.build.runId;
    $("site-status").querySelector("span").textContent="OBSERVATORY / LIVE";
    $("run-link").href=state.build.runUrl;
    $("artifact-status").textContent="Snapshot "+shaShort(state.build.consumerSourceSha);
    renderMachines(); renderMachine();
  } catch(error) {
    $("artifact-status").textContent="No validated artifact";
    $("site-status").querySelector("span").textContent="OBSERVATORY / PREVIEW";
    $("validation-state").textContent="Preview / data unavailable";
    $("machine-list").replaceChildren(textElement("p",error.message,"empty-note"));
    $("graph-stage").replaceChildren(textElement("div","The instrument has no validated source snapshot yet. This is an empty-state preview, not fabricated graph data.","graph-placeholder"));
    showDetail("Artifact unavailable","NOT VERIFIED",null,"The Pages build must generate the graph from the pinned consumer source before the gallery can display evidence.");
  }
}
loadEvidence();
