"use strict";

const MIN_HOLE = 1;
const MAX_HOLE = 7;
const TARGET_HOLE = 4;
const MAX_PLATE_COUNT = 7;
const LINKED_BOX_COUNT = 4;
const STORAGE_KEY = "gothic-lock-calculator-progress-v1";
const OUTPUT_VERSION_KEY = "gothic-lock-calculator-output-version";

const elements = {
  form: document.getElementById("puzzleForm"),
  plateCount: document.getElementById("plateCount"),
  positionsGrid: document.getElementById("positionsGrid"),
  movesGrid: document.getElementById("movesGrid"),
  status: document.getElementById("statusText"),
  movesResult: document.getElementById("movesResult"),
  traceResult: document.getElementById("traceResult"),
  resultSummary: document.getElementById("resultSummary"),
  exampleButton: document.getElementById("exampleButton"),
  clearButton: document.getElementById("clearButton"),
  installButton: document.getElementById("installButton")
};

let deferredInstallPrompt = null;
let completedMoveGroups = new Set();
let currentOutputVersion = 0;

function moveKey(move) {
  return `${move.plate}${move.direction}`;
}

function parseMoveKey(value) {
  const match = /^(\d+)([AD])$/.exec(value);
  if (!match) {
    throw new Error(`Некорректный ход '${value}'. Используй формат 1D или 4A.`);
  }

  return { plate: Number(match[1]), direction: match[2] };
}

function inverseMove(move) {
  return { plate: move.plate, direction: move.direction === "D" ? "A" : "D" };
}

function parseEffects(text, plateCount) {
  if (!text.trim()) {
    return [];
  }

  return text
    .split(/[,;\s]+/u)
    .map(token => token.trim().toUpperCase())
    .filter(Boolean)
    .map(token => {
      const move = parseMoveKey(token);
      if (move.plate < 1 || move.plate > plateCount) {
        throw new Error(`Пластина ${move.plate} вне диапазона 1..${plateCount}.`);
      }

      return {
        plate: move.plate,
        delta: move.direction === "D" ? -1 : 1
      };
    });
}

function addSelfEffectIfMissing(move, effects) {
  if (effects.some(effect => effect.plate === move.plate)) {
    return effects;
  }

  return [
    { plate: move.plate, delta: move.direction === "D" ? -1 : 1 },
    ...effects
  ];
}

function buildMoves(puzzle) {
  const parsed = new Map();

  for (const entry of puzzle.effectsByMove) {
    const move = entry.move;
    validateMove(move, puzzle.plateCount);
    parsed.set(moveKey(move), {
      move,
      effects: addSelfEffectIfMissing(move, parseEffects(entry.linked, puzzle.plateCount))
    });
  }

  for (let plate = 1; plate <= puzzle.plateCount; plate += 1) {
    const dMove = { plate, direction: "D" };
    const dKey = moveKey(dMove);
    if (!parsed.has(dKey)) {
      parsed.set(dKey, {
        move: dMove,
        effects: [{ plate, delta: -1 }]
      });
    }

    const aMove = { plate, direction: "A" };
    const aKey = moveKey(aMove);
    if (!parsed.has(aKey)) {
      const inverseEffects = parsed.get(dKey).effects.map(effect => ({
        plate: effect.plate,
        delta: -effect.delta
      }));
      parsed.set(aKey, {
        move: aMove,
        effects: inverseEffects
      });
    }
  }

  return [...parsed.values()].sort((left, right) => {
    if (left.move.plate !== right.move.plate) {
      return left.move.plate - right.move.plate;
    }

    return left.move.direction === right.move.direction ? 0 : left.move.direction === "D" ? -1 : 1;
  });
}

function validateMove(move, plateCount) {
  if (move.plate < 1 || move.plate > plateCount) {
    throw new Error(`Ход ${moveKey(move)} вне диапазона 1..${plateCount}.`);
  }

  if (move.direction !== "A" && move.direction !== "D") {
    throw new Error("Направление должно быть A или D.");
  }
}

function stateKey(positions) {
  return positions.join(",");
}

function applyEffects(state, effects) {
  const next = [...state];
  for (const effect of effects) {
    next[effect.plate - 1] += effect.delta;
  }

  return next.every(value => value >= MIN_HOLE && value <= MAX_HOLE) ? next : null;
}

class PriorityQueue {
  constructor(compare) {
    this.items = [];
    this.compare = compare;
  }

  get size() {
    return this.items.length;
  }

  enqueue(value) {
    this.items.push(value);
    this.bubbleUp(this.items.length - 1);
  }

  dequeue() {
    if (this.items.length === 0) {
      return null;
    }

    const first = this.items[0];
    const last = this.items.pop();
    if (this.items.length > 0) {
      this.items[0] = last;
      this.bubbleDown(0);
    }

    return first;
  }

  bubbleUp(index) {
    while (index > 0) {
      const parent = Math.floor((index - 1) / 2);
      if (this.compare(this.items[index], this.items[parent]) >= 0) {
        break;
      }

      [this.items[index], this.items[parent]] = [this.items[parent], this.items[index]];
      index = parent;
    }
  }

  bubbleDown(index) {
    while (true) {
      const left = index * 2 + 1;
      const right = left + 1;
      let smallest = index;

      if (left < this.items.length && this.compare(this.items[left], this.items[smallest]) < 0) {
        smallest = left;
      }

      if (right < this.items.length && this.compare(this.items[right], this.items[smallest]) < 0) {
        smallest = right;
      }

      if (smallest === index) {
        break;
      }

      [this.items[index], this.items[smallest]] = [this.items[smallest], this.items[index]];
      index = smallest;
    }
  }
}

function compareScore(left, right) {
  return left.steps === right.steps ? left.groups - right.groups : left.steps - right.steps;
}

function solve(puzzle) {
  const moves = buildMoves(puzzle);
  const start = [...puzzle.initialPositions];
  const startKey = stateKey(start);
  const startNode = `${startKey}|`;
  const target = Array.from({ length: puzzle.plateCount }, () => TARGET_HOLE).join(",");
  const queue = new PriorityQueue((left, right) => {
    const scoreComparison = compareScore(left.score, right.score);
    return scoreComparison !== 0 ? scoreComparison : left.order - right.order;
  });

  const bestScores = new Map([[startNode, { steps: 0, groups: 0 }]]);
  const previous = new Map();
  const states = new Map([[startKey, start]]);
  let order = 0;

  queue.enqueue({
    stateKey: startKey,
    lastMove: null,
    nodeKey: startNode,
    score: { steps: 0, groups: 0 },
    order: order += 1
  });

  while (queue.size > 0) {
    const current = queue.dequeue();
    const best = bestScores.get(current.nodeKey);
    if (!best || compareScore(current.score, best) !== 0) {
      continue;
    }

    if (current.stateKey === target) {
      return buildSolution(startNode, current.nodeKey, previous, states);
    }

    const currentState = states.get(current.stateKey);
    for (const candidate of moves) {
      const next = applyEffects(currentState, candidate.effects);
      if (!next) {
        continue;
      }

      const nextStateKey = stateKey(next);
      const candidateKey = moveKey(candidate.move);
      const nextNodeKey = `${nextStateKey}|${candidateKey}`;
      const addsGroup = current.lastMove !== candidateKey;
      const nextScore = {
        steps: current.score.steps + 1,
        groups: current.score.groups + (addsGroup ? 1 : 0)
      };
      const knownScore = bestScores.get(nextNodeKey);
      if (knownScore && compareScore(nextScore, knownScore) >= 0) {
        continue;
      }

      states.set(nextStateKey, next);
      bestScores.set(nextNodeKey, nextScore);
      previous.set(nextNodeKey, {
        previousNode: current.nodeKey,
        move: candidate.move
      });
      queue.enqueue({
        stateKey: nextStateKey,
        lastMove: candidateKey,
        nodeKey: nextNodeKey,
        score: nextScore,
        order: order += 1
      });
    }
  }

  return null;
}

function buildSolution(startNode, targetNode, previous, states) {
  const moves = [];
  const trace = [];
  let node = targetNode;

  trace.push(states.get(node.split("|")[0]));
  while (node !== startNode) {
    const item = previous.get(node);
    moves.push(item.move);
    node = item.previousNode;
    trace.push(states.get(node.split("|")[0]));
  }

  moves.reverse();
  trace.reverse();
  return {
    moves,
    trace,
    groupedMoves: groupConsecutiveMoves(moves),
    finalState: trace.at(-1)
  };
}

function groupConsecutiveMoves(moves) {
  const groups = [];
  for (const move of moves) {
    const key = moveKey(move);
    const last = groups.at(-1);
    if (last && moveKey(last.move) === key) {
      last.count += 1;
    } else {
      groups.push({ move, count: 1 });
    }
  }

  return groups;
}

function createWheel(values, selectedValue, options = {}) {
  const normalizedValues = values.map(value => String(value));
  const selected = normalizedValues.includes(String(selectedValue)) ? String(selectedValue) : normalizedValues[0];
  const wheel = document.createElement("div");
  wheel.className = `wheel-picker ${options.className ?? ""}`.trim();
  wheel.dataset.wheel = "";
  wheel.dataset.value = selected;
  wheel.setAttribute("role", "listbox");
  wheel.setAttribute("aria-label", options.label ?? "Выбор значения");

  for (const [key, value] of Object.entries(options.dataset ?? {})) {
    wheel.dataset[key] = value;
  }

  wheel.innerHTML = `
    <div class="wheel-selection" aria-hidden="true"></div>
    <div class="wheel-fade wheel-fade-top" aria-hidden="true"></div>
    <div class="wheel-fade wheel-fade-bottom" aria-hidden="true"></div>
    <div class="wheel-viewport" tabindex="0"></div>
  `;

  const viewport = wheel.querySelector(".wheel-viewport");
  for (const value of normalizedValues) {
    const item = document.createElement("button");
    item.className = "wheel-item";
    item.type = "button";
    item.dataset.value = value;
    item.setAttribute("role", "option");
    item.textContent = value || "-";
    item.addEventListener("click", () => {
      setWheelValue(wheel, value);
    });
    viewport.append(item);
  }

  let scrollFrame = 0;
  viewport.addEventListener("scroll", () => {
    cancelAnimationFrame(scrollFrame);
    scrollFrame = requestAnimationFrame(() => {
      syncWheelFromScroll(wheel, true);
    });
  }, { passive: true });

  viewport.addEventListener("keydown", event => {
    if (event.key !== "ArrowDown" && event.key !== "ArrowUp") {
      return;
    }

    event.preventDefault();
    const currentIndex = normalizedValues.indexOf(getWheelValue(wheel));
    const nextIndex = Math.min(
      normalizedValues.length - 1,
      Math.max(0, currentIndex + (event.key === "ArrowDown" ? 1 : -1))
    );
    setWheelValue(wheel, normalizedValues[nextIndex]);
  });

  updateWheelSelection(wheel);
  requestAnimationFrame(() => scrollWheelToValue(wheel, getWheelValue(wheel), true));
  return wheel;
}

function getWheelValue(wheel) {
  return wheel?.dataset.value ?? "";
}

function setWheelValue(wheel, value, options = {}) {
  if (!wheel) {
    return;
  }

  const normalizedValue = String(value ?? "");
  const items = [...wheel.querySelectorAll(".wheel-item")];
  const target = items.find(item => item.dataset.value === normalizedValue) ?? items[0];
  if (!target) {
    return;
  }

  const previousValue = wheel.dataset.value;
  wheel.dataset.value = target.dataset.value;
  updateWheelSelection(wheel);
  scrollWheelToValue(wheel, target.dataset.value, Boolean(options.immediate));

  if (!options.silent && previousValue !== wheel.dataset.value) {
    wheel.dispatchEvent(new Event("change", { bubbles: true }));
  }
}

function scrollWheelToValue(wheel, value, immediate) {
  const target = [...wheel.querySelectorAll(".wheel-item")]
    .find(item => item.dataset.value === String(value ?? ""));
  if (!target) {
    return;
  }

  const viewport = wheel.querySelector(".wheel-viewport");
  const scrollTop = target.offsetTop - ((viewport.clientHeight - target.offsetHeight) / 2);
  viewport.scrollTo({
    top: Math.max(0, scrollTop),
    behavior: immediate ? "auto" : "smooth"
  });
}

function syncWheelFromScroll(wheel, shouldDispatch) {
  const viewport = wheel.querySelector(".wheel-viewport");
  const items = [...wheel.querySelectorAll(".wheel-item")];
  const center = viewport.scrollTop + (viewport.clientHeight / 2);
  let best = items[0];
  let bestDistance = Number.POSITIVE_INFINITY;

  for (const item of items) {
    const itemCenter = item.offsetTop + (item.offsetHeight / 2);
    const distance = Math.abs(center - itemCenter);
    if (distance < bestDistance) {
      best = item;
      bestDistance = distance;
    }
  }

  if (!best) {
    return;
  }

  const previousValue = wheel.dataset.value;
  wheel.dataset.value = best.dataset.value;
  updateWheelSelection(wheel);

  if (shouldDispatch && previousValue !== wheel.dataset.value) {
    wheel.dispatchEvent(new Event("change", { bubbles: true }));
  }
}

function updateWheelSelection(wheel) {
  for (const item of wheel.querySelectorAll(".wheel-item")) {
    const isSelected = item.dataset.value === wheel.dataset.value;
    item.classList.toggle("selected", isSelected);
    item.setAttribute("aria-selected", String(isSelected));
  }
}

function createNumberWheel(min, max, selected, options = {}) {
  const values = [];
  for (let value = min; value <= max; value += 1) {
    values.push(String(value));
  }

  return createWheel(values, selected, options);
}

function setupPlateCountWheel(plateCount) {
  elements.plateCount.replaceChildren(createNumberWheel(1, MAX_PLATE_COUNT, plateCount, {
    className: "plate-wheel",
    label: "Количество пластин"
  }));
}

function getPlateCountWheel() {
  return elements.plateCount.querySelector("[data-wheel]");
}

function readPlateCount() {
  const plateCount = Number.parseInt(getWheelValue(getPlateCountWheel()), 10);
  if (!Number.isInteger(plateCount) || plateCount < 1 || plateCount > MAX_PLATE_COUNT) {
    throw new Error(`Количество пластин должно быть от 1 до ${MAX_PLATE_COUNT}.`);
  }

  return plateCount;
}

function readLinkedTokens(row) {
  return [...row.querySelectorAll("[data-link-picker]")].map(picker => {
    const plate = getWheelValue(picker.querySelector("[data-linked-plate]"));
    const direction = getWheelValue(picker.querySelector("[data-linked-direction]"));
    return plate ? `${plate}${direction}` : "";
  });
}

function createLinkPicker(index, plateCount) {
  const picker = document.createElement("div");
  picker.className = "link-picker";
  picker.dataset.linkPicker = "";
  picker.innerHTML = `<span>Вместе ${index}</span>`;
  const plateWheel = createWheel(["", ...Array.from({ length: plateCount }, (_, itemIndex) => String(itemIndex + 1))], "", {
    className: "link-wheel link-number-wheel",
    label: `Пластина вместе ${index}`,
    dataset: { linkedPlate: "" }
  });
  const directionWheel = createWheel(["D", "A"], "D", {
    className: "link-wheel link-direction-wheel",
    label: `Направление вместе ${index}`,
    dataset: { linkedDirection: "" }
  });
  plateWheel.addEventListener("change", () => {
    if (!getWheelValue(plateWheel)) {
      setWheelValue(directionWheel, "D", { silent: true });
    }
  });
  picker.append(plateWheel, directionWheel);
  return picker;
}

function captureProgressSnapshot() {
  return {
    positions: [...elements.positionsGrid.querySelectorAll("[data-position-input]")].map(input => getWheelValue(input)),
    moves: [...elements.movesGrid.querySelectorAll("[data-move-row]")].map(row => ({
      plate: Number(row.dataset.plate),
      direction: "D",
      linked: readLinkedTokens(row)
    }))
  };
}

function readPuzzle() {
  const plateCount = readPlateCount();
  const positionInputs = [...elements.positionsGrid.querySelectorAll("[data-position-input]")];
  const initialPositions = positionInputs.map((input, index) => {
    const value = Number.parseInt(getWheelValue(input), 10);
    if (!Number.isInteger(value) || value < MIN_HOLE || value > MAX_HOLE) {
      throw new Error(`Позиция штифта ${index + 1}: нужно число от ${MIN_HOLE} до ${MAX_HOLE}.`);
    }

    return value;
  });

  const effectsByMove = [...elements.movesGrid.querySelectorAll("[data-move-row]")].flatMap(row => {
    const plate = Number(row.dataset.plate);
    const direction = "D";
    const linked = readLinkedTokens(row)
      .filter(Boolean)
      .join(", ");

    if (!linked && direction === "D") {
      return [];
    }

    return [{ move: { plate, direction }, linked }];
  });

  return { plateCount, initialPositions, effectsByMove };
}

function buildDynamicInputs(plateCount) {
  document.documentElement.style.setProperty("--plate-count", String(plateCount));
  elements.positionsGrid.replaceChildren();
  elements.movesGrid.replaceChildren();

  for (let plate = 1; plate <= plateCount; plate += 1) {
    const label = document.createElement("div");
    label.className = "position-field";
    label.innerHTML = `<span>${plate}</span>`;
    label.append(createNumberWheel(MIN_HOLE, MAX_HOLE, TARGET_HOLE, {
      className: "position-wheel",
      label: `Позиция штифта ${plate}`,
      dataset: { positionInput: "" }
    }));
    elements.positionsGrid.append(label);
  }

  for (let plate = 1; plate <= plateCount; plate += 1) {
    const row = document.createElement("article");
    row.className = "move-card";
    row.dataset.moveRow = "";
    row.dataset.plate = String(plate);
    row.innerHTML = `
      <div class="move-index">${plate}D</div>
      <div class="together-block" aria-label="Что двигается вместе">
        <span class="together-title">Вместе</span>
        <div class="together-grid"></div>
      </div>
    `;
    const togetherBlock = row.querySelector(".together-grid");
    for (let index = 1; index <= LINKED_BOX_COUNT; index += 1) {
      togetherBlock.append(createLinkPicker(index, plateCount));
    }
    elements.movesGrid.append(row);
  }
}

function setPositions(positions) {
  [...elements.positionsGrid.querySelectorAll("[data-position-input]")].forEach((input, index) => {
    const value = Number.parseInt(positions[index], 10);
    setWheelValue(input, Number.isInteger(value) && value >= MIN_HOLE && value <= MAX_HOLE ? String(value) : String(TARGET_HOLE), {
      silent: true,
      immediate: true
    });
  });
}

function setMove(plate, direction, linked = []) {
  const row = elements.movesGrid.querySelector(`[data-move-row][data-plate="${plate}"]`);
  if (!row) {
    return;
  }

  [...row.querySelectorAll("[data-link-picker]")].forEach((picker, index) => {
    const token = linked[index] ?? "";
    const plateSelect = picker.querySelector("[data-linked-plate]");
    const directionSelect = picker.querySelector("[data-linked-direction]");

    if (!token) {
      setWheelValue(plateSelect, "", { silent: true, immediate: true });
      setWheelValue(directionSelect, "D", { silent: true, immediate: true });
      return;
    }

    try {
      const move = parseMoveKey(String(token).trim().toUpperCase());
      setWheelValue(plateSelect, move.plate <= readPlateCount() ? String(move.plate) : "", {
        silent: true,
        immediate: true
      });
      setWheelValue(directionSelect, move.direction, { silent: true, immediate: true });
    } catch {
      setWheelValue(plateSelect, "", { silent: true, immediate: true });
      setWheelValue(directionSelect, "D", { silent: true, immediate: true });
    }
  });
}

function loadExample() {
  setupPlateCountWheel(5);
  buildDynamicInputs(5);
  setPositions([6, 3, 2, 1, 7]);
  setMove(1, "D", ["4D"]);
  setMove(2, "D", ["5D"]);
  setMove(3, "D", ["5A"]);
  setMove(4, "D", ["5A"]);
  setMove(5, "D", []);
  clearOutput();
  setStatus("Загружен пример.", false);
}

function clearOutput() {
  resetMoveChecklist();
  elements.movesResult.className = "move-output empty";
  elements.traceResult.className = "trace-output empty";
  elements.movesResult.textContent = "Нет расчета.";
  elements.traceResult.textContent = "Нет расчета.";
  elements.resultSummary.textContent = "Заполни данные и нажми расчет.";
}

function resetMoveChecklist() {
  completedMoveGroups = new Set();
  currentOutputVersion += 1;
  sessionStorage.setItem(OUTPUT_VERSION_KEY, String(currentOutputVersion));
}

function updateMoveChecklistState() {
  const chips = [...elements.movesResult.querySelectorAll(".move-chip")];
  let firstOpenFound = false;
  for (const chip of chips) {
    const index = Number(chip.dataset.groupIndex);
    const isDone = completedMoveGroups.has(index);
    chip.classList.toggle("done", isDone);
    chip.classList.toggle("current", !isDone && !firstOpenFound);
    const checkbox = chip.querySelector("[data-move-done]");
    if (checkbox) {
      checkbox.checked = isDone;
    }
    if (!isDone && !firstOpenFound) {
      firstOpenFound = true;
    }
  }
}

function renderSolution(solution) {
  resetMoveChecklist();
  elements.movesResult.className = `move-output ${solution.groupedMoves.length > 18 ? "dense-output" : ""}`;
  elements.movesResult.replaceChildren();
  solution.groupedMoves.forEach((group, index) => {
    const item = document.createElement("label");
    item.className = "move-chip";
    item.dataset.groupIndex = String(index);
    const token = group.count > 1 ? `${moveKey(group.move)} x ${group.count}` : moveKey(group.move);
    item.innerHTML = `
      <input data-move-done type="checkbox" aria-label="Отметить ход ${index + 1} выполненным">
      <span>${String(index + 1).padStart(2, "0")}. ${token}</span>
    `;
    item.querySelector("[data-move-done]").addEventListener("change", event => {
      if (event.target.checked) {
        completedMoveGroups.add(index);
      } else {
        completedMoveGroups.delete(index);
      }
      updateMoveChecklistState();
    });
    elements.movesResult.append(item);
  });
  updateMoveChecklistState();

  elements.traceResult.className = `trace-output ${solution.moves.length > 28 ? "dense-output" : ""} ${solution.moves.length > 56 ? "ultra-dense-output" : ""}`;
  elements.traceResult.replaceChildren();
  const startLine = document.createElement("div");
  startLine.className = "trace-line";
  startLine.textContent = `00. старт : ${solution.trace[0].join(" ")}`;
  elements.traceResult.append(startLine);

  solution.moves.forEach((move, index) => {
    const item = document.createElement("div");
    item.className = "trace-line";
    item.textContent = `${String(index + 1).padStart(2, "0")}. ${moveKey(move).padEnd(5, " ")}: ${solution.trace[index + 1].join(" ")}`;
    elements.traceResult.append(item);
  });

  elements.resultSummary.textContent = `Ходов: ${solution.moves.length}, групп: ${solution.groupedMoves.length}.`;
}

function setStatus(message, isError) {
  elements.status.textContent = message;
  elements.status.classList.toggle("error", isError);
}

function serializeProgress() {
  return {
    version: 1,
    plateCount: readPlateCount(),
    positions: [...elements.positionsGrid.querySelectorAll("[data-position-input]")].map(input => getWheelValue(input)),
    moves: [...elements.movesGrid.querySelectorAll("[data-move-row]")].map(row => ({
      plate: Number(row.dataset.plate),
      direction: "D",
      linked: readLinkedTokens(row)
    }))
  };
}

function saveProgress() {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(serializeProgress()));
}

function loadProgress() {
  const json = localStorage.getItem(STORAGE_KEY);
  if (!json) {
    return false;
  }

  const progress = JSON.parse(json);
  const plateCount = Math.min(MAX_PLATE_COUNT, Math.max(1, Number(progress.plateCount) || 5));
  setupPlateCountWheel(plateCount);
  buildDynamicInputs(plateCount);
  setPositions(progress.positions ?? []);
  for (const move of progress.moves ?? []) {
    setMove(move.plate, move.direction === "A" ? "A" : "D", move.linked ?? []);
  }

  return true;
}

function clearAll() {
  localStorage.removeItem(STORAGE_KEY);
  setupPlateCountWheel(5);
  buildDynamicInputs(5);
  clearOutput();
  setStatus("Поля очищены.", false);
}

function init() {
  setupPlateCountWheel(5);
  buildDynamicInputs(5);
  if (!loadProgress()) {
    loadExample();
  }

  elements.plateCount.addEventListener("change", () => {
    try {
      const snapshot = captureProgressSnapshot();
      const plateCount = readPlateCount();
      buildDynamicInputs(plateCount);
      setPositions(snapshot.positions.slice(0, plateCount));
      for (const move of snapshot.moves) {
        if (move.plate <= plateCount) {
          setMove(move.plate, move.direction === "A" ? "A" : "D", move.linked);
        }
      }
      saveProgress();
      clearOutput();
      setStatus(`Создано зон: ${plateCount}.`, false);
    } catch (error) {
      setStatus(error.message, true);
    }
  });

  elements.form.addEventListener("input", () => {
    try {
      clearOutput();
      saveProgress();
    } catch {
      // Incomplete input is allowed while editing.
    }
  });

  elements.form.addEventListener("change", () => {
    try {
      clearOutput();
      saveProgress();
    } catch {
      // Incomplete input is allowed while editing.
    }
  });

  elements.form.addEventListener("submit", event => {
    event.preventDefault();
    try {
      const puzzle = readPuzzle();
      saveProgress();
      const solution = solve(puzzle);
      if (!solution) {
        clearOutput();
        setStatus("Решение не найдено. Проверь связи и начальные позиции.", true);
        return;
      }

      renderSolution(solution);
      setStatus("Готово.", false);
    } catch (error) {
      clearOutput();
      setStatus(error.message, true);
    }
  });

  elements.exampleButton.addEventListener("click", () => {
    loadExample();
    saveProgress();
  });

  elements.clearButton.addEventListener("click", clearAll);

  window.addEventListener("beforeinstallprompt", event => {
    event.preventDefault();
    deferredInstallPrompt = event;
    elements.installButton.hidden = false;
  });

  elements.installButton.addEventListener("click", async () => {
    if (!deferredInstallPrompt) {
      return;
    }

    deferredInstallPrompt.prompt();
    await deferredInstallPrompt.userChoice;
    deferredInstallPrompt = null;
    elements.installButton.hidden = true;
  });

  if ("serviceWorker" in navigator) {
    navigator.serviceWorker.register("./service-worker.js").catch(() => {
      setStatus("Оффлайн-кеш не включился. Расчет всё равно работает.", true);
    });
  }
}

init();
