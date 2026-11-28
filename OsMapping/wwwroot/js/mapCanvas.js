const backgroundColour = '#c4c7cc';
const selectionColour = '#b91c1c';
const enabledPageFill = 'rgba(37, 99, 235, 0.18)';
const enabledPageStroke = 'rgba(29, 78, 216, 0.95)';
const disabledPageFill = 'rgba(170, 170, 170, 0.45)';
const disabledPageStroke = 'rgba(110, 110, 110, 0.9)';
const pageLabelFont = '12px system-ui, sans-serif';
const clickTolerancePixels = 4;
const zoomSensitivity = 0.0015;
const fitPaddingFactor = 1.05;
const initialMetresPerPixel = 10;

let state = null;

export function init(canvasElement, dotNetRef) {
    state = createState(canvasElement, dotNetRef);
    attachListeners(state);
    observeResize(state);
    resizeCanvas(state);
}

export function setSheets(sheets) {
    const previousSheets = state.sheets;
    state.sheets = sheets.map(sheet => createSheetEntry(sheet, previousSheets));
    requestDraw(state);
}

export function fitTo(rect) {
    state.pendingFit = rect;
    applyPendingFit(state);
    requestDraw(state);
}

export function setLayout(pages) {
    state.pages = pages;
    requestDraw(state);
}

export function setSelection(rect) {
    state.selection = rect;
    requestDraw(state);
}

export function clearSelection() {
    state.selection = null;
    state.draftSelection = null;
    requestDraw(state);
}

export function setSelectMode(enabled) {
    state.selectMode = enabled;
    updateCursor(state);
}

export function getPreference(key) {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
}

export function setPreference(key, value) {
    try {
        window.localStorage.setItem(key, String(value));
    } catch {
        return;
    }
}

export function openUrl(url) {
    window.open(url, '_blank');
}

export function download(url) {
    const link = document.createElement('a');
    link.href = url;
    link.download = '';
    document.body.appendChild(link);
    link.click();
    link.remove();
}

export function dispose() {
    if (!state) {
        return;
    }
    detachListeners(state);
    state.resizeObserver.disconnect();
    state = null;
}

function createState(canvas, dotNetRef) {
    const newState = {
        canvas,
        context: canvas.getContext('2d'),
        dotNetRef,
        pixelRatio: 1,
        view: { centreEasting: 0, centreNorthing: 0, metresPerPixel: initialMetresPerPixel },
        sheets: [],
        pages: [],
        selection: null,
        draftSelection: null,
        pendingFit: null,
        selectMode: false,
        drag: null,
        drawRequested: false,
        resizeObserver: null,
        handlers: null
    };
    newState.handlers = createHandlers(newState);
    return newState;
}

function createHandlers(currentState) {
    return {
        wheel: event => onWheel(currentState, event),
        pointerdown: event => onPointerDown(currentState, event),
        pointermove: event => onPointerMove(currentState, event),
        pointerup: event => onPointerUp(currentState, event),
        pointercancel: () => onPointerCancel(currentState)
    };
}

function attachListeners(currentState) {
    for (const [eventName, handler] of Object.entries(currentState.handlers)) {
        currentState.canvas.addEventListener(eventName, handler, { passive: false });
    }
    updateCursor(currentState);
}

function detachListeners(currentState) {
    for (const [eventName, handler] of Object.entries(currentState.handlers)) {
        currentState.canvas.removeEventListener(eventName, handler);
    }
}

function observeResize(currentState) {
    currentState.resizeObserver = new ResizeObserver(() => resizeCanvas(currentState));
    currentState.resizeObserver.observe(currentState.canvas);
}

function resizeCanvas(currentState) {
    const ratio = window.devicePixelRatio || 1;
    currentState.pixelRatio = ratio;
    currentState.canvas.width = Math.round(viewWidth(currentState) * ratio);
    currentState.canvas.height = Math.round(viewHeight(currentState) * ratio);
    applyPendingFit(currentState);
    draw(currentState);
}

function viewWidth(currentState) {
    return currentState.canvas.clientWidth;
}

function viewHeight(currentState) {
    return currentState.canvas.clientHeight;
}

function hasVisibleSize(currentState) {
    return viewWidth(currentState) > 0 && viewHeight(currentState) > 0;
}

function applyPendingFit(currentState) {
    const rect = currentState.pendingFit;
    if (!rect || !hasVisibleSize(currentState)) {
        return;
    }
    const metresPerPixelAcross = (rect.east - rect.west) / viewWidth(currentState);
    const metresPerPixelDown = (rect.north - rect.south) / viewHeight(currentState);
    const metresPerPixel = Math.max(metresPerPixelAcross, metresPerPixelDown) * fitPaddingFactor;
    currentState.view = {
        centreEasting: (rect.west + rect.east) / 2,
        centreNorthing: (rect.south + rect.north) / 2,
        metresPerPixel: metresPerPixel > 0 ? metresPerPixel : initialMetresPerPixel
    };
    currentState.pendingFit = null;
}

function createSheetEntry(sheet, previousSheets) {
    const previous = previousSheets.find(entry => entry.id === sheet.id);
    const image = previous ? previous.image : loadImage(sheet.imageUrl);
    return { id: sheet.id, extent: sheet.extent, owned: sheet.owned, image };
}

function loadImage(url) {
    const image = new Image();
    image.onload = () => {
        if (state) {
            requestDraw(state);
        }
    };
    image.src = url;
    return image;
}

function isImageReady(image) {
    return image.complete && image.naturalWidth > 0;
}

function worldToScreen(currentState, easting, northing) {
    const view = currentState.view;
    return {
        x: ((easting - view.centreEasting) / view.metresPerPixel) + (viewWidth(currentState) / 2),
        y: (viewHeight(currentState) / 2) - ((northing - view.centreNorthing) / view.metresPerPixel)
    };
}

function screenToWorld(currentState, x, y) {
    const view = currentState.view;
    return {
        easting: view.centreEasting + ((x - (viewWidth(currentState) / 2)) * view.metresPerPixel),
        northing: view.centreNorthing - ((y - (viewHeight(currentState) / 2)) * view.metresPerPixel)
    };
}

function toScreenRect(currentState, area) {
    const topLeft = worldToScreen(currentState, area.west, area.north);
    const bottomRight = worldToScreen(currentState, area.east, area.south);
    return { x: topLeft.x, y: topLeft.y, width: bottomRight.x - topLeft.x, height: bottomRight.y - topLeft.y };
}

function worldRectFromScreenPoints(currentState, first, second) {
    const firstWorld = screenToWorld(currentState, first.x, first.y);
    const secondWorld = screenToWorld(currentState, second.x, second.y);
    return {
        west: Math.min(firstWorld.easting, secondWorld.easting),
        south: Math.min(firstWorld.northing, secondWorld.northing),
        east: Math.max(firstWorld.easting, secondWorld.easting),
        north: Math.max(firstWorld.northing, secondWorld.northing)
    };
}

function requestDraw(currentState) {
    if (currentState.drawRequested) {
        return;
    }
    currentState.drawRequested = true;
    window.requestAnimationFrame(() => {
        currentState.drawRequested = false;
        draw(currentState);
    });
}

function draw(currentState) {
    const context = currentState.context;
    const ratio = currentState.pixelRatio;
    context.setTransform(ratio, 0, 0, ratio, 0, 0);
    context.fillStyle = backgroundColour;
    context.fillRect(0, 0, viewWidth(currentState), viewHeight(currentState));
    context.imageSmoothingEnabled = true;
    context.imageSmoothingQuality = 'high';
    drawSheets(currentState);
    drawPages(currentState);
    drawSelection(currentState, currentState.selection);
    drawSelection(currentState, currentState.draftSelection);
}

function drawSheets(currentState) {
    for (const sheet of currentState.sheets) {
        drawSheet(currentState, sheet);
    }
}

function drawSheet(currentState, sheet) {
    if (!isImageReady(sheet.image)) {
        return;
    }
    const context = currentState.context;
    const owned = toScreenRect(currentState, sheet.owned);
    const extent = toScreenRect(currentState, sheet.extent);
    context.save();
    context.beginPath();
    context.rect(owned.x, owned.y, owned.width, owned.height);
    context.clip();
    context.drawImage(sheet.image, extent.x, extent.y, extent.width, extent.height);
    context.restore();
}

function drawPages(currentState) {
    for (const page of currentState.pages) {
        const rect = toScreenRect(currentState, page.area);
        if (page.enabled) {
            drawEnabledPage(currentState.context, rect, page);
        } else {
            drawDisabledPage(currentState.context, rect);
        }
    }
}

function drawEnabledPage(context, rect, page) {
    context.setLineDash([]);
    context.fillStyle = enabledPageFill;
    context.fillRect(rect.x, rect.y, rect.width, rect.height);
    context.strokeStyle = enabledPageStroke;
    context.lineWidth = 1.5;
    context.strokeRect(rect.x, rect.y, rect.width, rect.height);
    drawPageLabel(context, rect, page);
}

function drawPageLabel(context, rect, page) {
    context.fillStyle = enabledPageStroke;
    context.font = pageLabelFont;
    context.textBaseline = 'top';
    context.fillText(`R${page.row + 1} C${page.column + 1}`, rect.x + 4, rect.y + 4);
}

function drawDisabledPage(context, rect) {
    context.setLineDash([]);
    context.fillStyle = disabledPageFill;
    context.fillRect(rect.x, rect.y, rect.width, rect.height);
    context.strokeStyle = disabledPageStroke;
    context.lineWidth = 1;
    context.strokeRect(rect.x, rect.y, rect.width, rect.height);
    drawCross(context, rect);
}

function drawCross(context, rect) {
    context.beginPath();
    context.moveTo(rect.x, rect.y);
    context.lineTo(rect.x + rect.width, rect.y + rect.height);
    context.moveTo(rect.x + rect.width, rect.y);
    context.lineTo(rect.x, rect.y + rect.height);
    context.stroke();
}

function drawSelection(currentState, selection) {
    if (!selection) {
        return;
    }
    const context = currentState.context;
    const rect = toScreenRect(currentState, selection);
    context.setLineDash([6, 4]);
    context.strokeStyle = selectionColour;
    context.lineWidth = 2;
    context.strokeRect(rect.x, rect.y, rect.width, rect.height);
    context.setLineDash([]);
}

function pointerPosition(currentState, event) {
    const bounds = currentState.canvas.getBoundingClientRect();
    return { x: event.clientX - bounds.left, y: event.clientY - bounds.top };
}

function distanceBetween(first, second) {
    return Math.hypot(second.x - first.x, second.y - first.y);
}

function onWheel(currentState, event) {
    event.preventDefault();
    const cursor = pointerPosition(currentState, event);
    const zoomFactor = Math.exp(event.deltaY * zoomSensitivity);
    zoomAround(currentState, cursor, zoomFactor);
    requestDraw(currentState);
}

function zoomAround(currentState, cursor, zoomFactor) {
    const anchor = screenToWorld(currentState, cursor.x, cursor.y);
    const view = currentState.view;
    view.metresPerPixel = view.metresPerPixel * zoomFactor;
    view.centreEasting = anchor.easting - ((cursor.x - (viewWidth(currentState) / 2)) * view.metresPerPixel);
    view.centreNorthing = anchor.northing + ((cursor.y - (viewHeight(currentState) / 2)) * view.metresPerPixel);
}

function panBy(currentState, deltaX, deltaY) {
    const view = currentState.view;
    view.centreEasting = view.centreEasting - (deltaX * view.metresPerPixel);
    view.centreNorthing = view.centreNorthing + (deltaY * view.metresPerPixel);
}

function onPointerDown(currentState, event) {
    if (event.button !== 0) {
        return;
    }
    currentState.canvas.setPointerCapture(event.pointerId);
    const point = pointerPosition(currentState, event);
    currentState.drag = {
        start: point,
        last: point,
        selecting: currentState.selectMode || event.shiftKey,
        moved: false
    };
}

function onPointerMove(currentState, event) {
    const drag = currentState.drag;
    if (!drag) {
        return;
    }
    const point = pointerPosition(currentState, event);
    if (distanceBetween(drag.start, point) > clickTolerancePixels) {
        drag.moved = true;
    }
    if (drag.selecting) {
        updateDraftSelection(currentState, drag, point);
    } else {
        panBy(currentState, point.x - drag.last.x, point.y - drag.last.y);
    }
    drag.last = point;
    requestDraw(currentState);
}

function updateDraftSelection(currentState, drag, point) {
    if (!drag.moved) {
        return;
    }
    currentState.draftSelection = worldRectFromScreenPoints(currentState, drag.start, point);
}

function onPointerUp(currentState, event) {
    const drag = currentState.drag;
    if (!drag) {
        return;
    }
    currentState.drag = null;
    if (!drag.moved) {
        togglePageAt(currentState, pointerPosition(currentState, event));
        return;
    }
    if (drag.selecting) {
        completeSelection(currentState);
    }
}

function onPointerCancel(currentState) {
    currentState.drag = null;
    currentState.draftSelection = null;
    requestDraw(currentState);
}

function completeSelection(currentState) {
    const selection = currentState.draftSelection;
    currentState.draftSelection = null;
    if (!selection) {
        return;
    }
    currentState.selection = selection;
    requestDraw(currentState);
    currentState.dotNetRef.invokeMethodAsync('OnSelectionChanged', selection.west, selection.south, selection.east, selection.north);
}

function togglePageAt(currentState, point) {
    const page = findPageAt(currentState, point);
    if (!page) {
        return;
    }
    currentState.dotNetRef.invokeMethodAsync('OnPageToggled', page.row, page.column);
}

function findPageAt(currentState, point) {
    const world = screenToWorld(currentState, point.x, point.y);
    let closestPage = null;
    let closestDistance = Infinity;
    for (const page of currentState.pages) {
        if (!areaContains(page.area, world)) {
            continue;
        }
        const distance = distanceToAreaCentre(page.area, world);
        if (distance < closestDistance) {
            closestPage = page;
            closestDistance = distance;
        }
    }
    return closestPage;
}

function areaContains(area, world) {
    return world.easting >= area.west && world.easting <= area.east
        && world.northing >= area.south && world.northing <= area.north;
}

function distanceToAreaCentre(area, world) {
    const centreEasting = (area.west + area.east) / 2;
    const centreNorthing = (area.south + area.north) / 2;
    return Math.hypot(world.easting - centreEasting, world.northing - centreNorthing);
}

function updateCursor(currentState) {
    currentState.canvas.style.cursor = currentState.selectMode ? 'crosshair' : 'grab';
}
