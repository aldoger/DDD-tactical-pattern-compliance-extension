import * as fs from 'fs';
import * as path from 'path';
import { spawn } from 'child_process';
import * as vscode from 'vscode';

/** Published C# analyzer, relative to the extension root (`dotnet publish -c Release -o <extension>/server`). */
const SERVER_DLL = path.join('server', 'DomainTacticalPatternCompliance.dll');

/** Folders that never contain hand-written source: build output, VCS and tooling. */
const SKIPPED_DIRS = new Set(['bin', 'obj', '.git', '.vs', '.vscode', 'node_modules']);

/** The table view in the bottom panel (declared under "views" in package.json). */
const VIEW_ID = 'dddCompliance.violations';

/** One violation as the C# analyzer writes it to stdout. */
interface Violation {
    className: string;
    constraint: string;   // "CONSTRAINT_C4"
    message: string;      // description of the constraint
    detail: string;       // what exactly is wrong
    file: string | null;  // full path of the file that declares the class (null when not found)
    line: number | null;  // 1-based line of the class declaration
}

let output: vscode.OutputChannel;
let violationsView: ViolationsViewProvider;
let isRunning = false;


export function activate(context: vscode.ExtensionContext) {
    output = vscode.window.createOutputChannel('DDD Compliance');
    violationsView = new ViolationsViewProvider();

    context.subscriptions.push(
        output,
        vscode.window.registerWebviewViewProvider(VIEW_ID, violationsView),
        vscode.commands.registerCommand(
            'ddd-tactical-pattern-compliance.checkCompliance',
            () => checkCompliance(context)
        )
    );
}

export function deactivate() {}


async function checkCompliance(context: vscode.ExtensionContext): Promise<void> {
    if (isRunning) {
        vscode.window.showInformationMessage('A DDD compliance check is already running.');
        return;
    }

    const dirs = await selectDirectories();
    if (!dirs || dirs.length === 0) {
        return;
    }

    const serverDll = context.asAbsolutePath(SERVER_DLL);
    if (!fs.existsSync(serverDll)) {
        vscode.window.showErrorMessage(
            `Analyzer not found at ${serverDll}. Publish the C# project into the extension's "server" folder first.`
        );
        return;
    }

    isRunning = true;
    try {
        // The analyzer reads the files from disk, so save open editors first.
        await vscode.workspace.saveAll(false);

        const result = await vscode.window.withProgress(
            { location: vscode.ProgressLocation.Notification, title: 'DDD compliance', cancellable: true },
            async (progress, token) => {
                progress.report({ message: 'Scanning for C# files…' });
                const files = await getProgramFiles(dirs);

                if (token.isCancellationRequested) {
                    throw new vscode.CancellationError();
                }
                if (files.length === 0) {
                    return { files, violations: [] as Violation[] };
                }

                progress.report({ message: `Analyzing ${files.length} files…` });
                const violations = await runAnalyzer(serverDll, files, token);
                return { files, violations };
            }
        );

        if (result.files.length === 0) {
            vscode.window.showInformationMessage(`No C# files found in ${dirs.map(d => d.fsPath).join(', ')}.`);
            return;
        }

        violationsView.show(result.violations, dirs.map(d => d.fsPath), result.files.length);
        await violationsView.reveal();
    } catch (error) {
        if (error instanceof vscode.CancellationError) {
            return;
        }
        const message = error instanceof Error ? error.message : String(error);
        // Not awaited, so the next check can start while this message is still open.
        vscode.window
            .showErrorMessage(`DDD compliance check failed: ${message}`, 'Show Log')
            .then(choice => {
                if (choice === 'Show Log') {
                    output.show(true);
                }
            });
    } finally {
        isRunning = false;
    }
}

type FolderPickItem = vscode.QuickPickItem & { action: 'run' | 'add' | 'remove' | 'none'; uri?: vscode.Uri };

/**
 * Lets the user pick one or more folders, e.g. the domain project and the infrastructure
 * project where the repositories live. The open dialog can only multi-select folders that
 * share a parent, so after each dialog a list is shown to add folders from elsewhere,
 * remove one, or start the check.
 */
export async function selectDirectories(): Promise<vscode.Uri[] | undefined> {
    const selected: vscode.Uri[] = [];
    let openDialog = true;

    for (;;) {
        if (openDialog) {
            const last = selected[selected.length - 1];
            const picked = await vscode.window.showOpenDialog({
                canSelectFiles: false,
                canSelectFolders: true,
                canSelectMany: true,
                defaultUri: last ? vscode.Uri.joinPath(last, '..') : vscode.workspace.workspaceFolders?.[0]?.uri,
                openLabel: selected.length === 0 ? 'Select Folder(s)' : 'Add Folder(s)',
                title: 'Select folder(s) to check for DDD compliance',
            });
            for (const uri of picked ?? []) {
                if (!selected.some(s => pathKey(s.fsPath) === pathKey(uri.fsPath))) {
                    selected.push(uri);
                }
            }
            if (selected.length === 0) {
                return undefined;   // the first dialog was cancelled
            }
            openDialog = false;
        }

        const items: FolderPickItem[] = [
            { label: `$(play) Check ${selected.length} folder(s)`, action: 'run' },
            { label: '$(add) Add another folder…', action: 'add' },
            { label: 'Selected folders (pick one to remove it)', kind: vscode.QuickPickItemKind.Separator, action: 'none' },
            ...selected.map(uri => ({
                label: `$(folder) ${path.basename(uri.fsPath)}`,
                description: uri.fsPath,
                action: 'remove' as const,
                uri,
            })),
        ];
        const choice = await vscode.window.showQuickPick(items, {
            title: 'DDD compliance: folders to check',
            placeHolder: 'Start the check, add a folder (e.g. Infrastructure), or pick a folder to remove it',
            ignoreFocusOut: true,
        });

        if (!choice) {
            return undefined;
        }
        if (choice.action === 'run') {
            return selected;
        }
        if (choice.action === 'add') {
            openDialog = true;
        } else if (choice.action === 'remove' && choice.uri) {
            selected.splice(selected.indexOf(choice.uri), 1);
            openDialog = selected.length === 0;
        }
    }
}

/**
 * Collects the .cs files of all folders. A file is listed once even if the folders overlap
 * (one selected folder inside another), because the analyzer would otherwise see every class twice.
 */
export async function getProgramFiles(dirs: vscode.Uri[]): Promise<vscode.Uri[]> {
    const programFiles: vscode.Uri[] = [];
    const seenFiles = new Set<string>();
    const visitedDirs = new Set<string>();

    async function readDirRecursive(currentDir: vscode.Uri): Promise<void> {
        const dirKey = pathKey(currentDir.fsPath);
        if (visitedDirs.has(dirKey)) {
            return;
        }
        visitedDirs.add(dirKey);

        const entries = await vscode.workspace.fs.readDirectory(currentDir);

        for (const [name, type] of entries) {
            const fileUri = vscode.Uri.joinPath(currentDir, name);

            if (type === vscode.FileType.Directory) {
                if (!SKIPPED_DIRS.has(name)) {
                    await readDirRecursive(fileUri);
                }
            } else if (type === vscode.FileType.File && name.endsWith('.cs')) {
                const fileKey = pathKey(fileUri.fsPath);
                if (!seenFiles.has(fileKey)) {
                    seenFiles.add(fileKey);
                    programFiles.push(fileUri);
                }
            }
        }
    }

    for (const dir of dirs) {
        await readDirRecursive(dir);
    }
    return programFiles;
}

/** Key for comparing paths; Windows and macOS file systems ignore case by default. */
function pathKey(p: string): string {
    const normalized = path.normalize(p);
    return process.platform === 'win32' || process.platform === 'darwin' ? normalized.toLowerCase() : normalized;
}

/**
 * Path shown in the table: relative to the deepest checked folder that contains the file.
 * With more than one folder it starts with that folder's name, e.g. "Infrastructure/Repositories/OrderRepository.cs".
 */
function displayPath(file: string, folders: string[]): string {
    let best: { folder: string; rel: string } | undefined;
    for (const folder of folders) {
        const rel = path.relative(folder, file);
        const inside = rel !== '' && rel !== '..' && !rel.startsWith('..' + path.sep) && !path.isAbsolute(rel);
        if (inside && (!best || rel.length < best.rel.length)) {
            best = { folder, rel };
        }
    }
    if (!best) {
        return file;
    }
    return folders.length > 1 ? path.join(path.basename(best.folder), best.rel) : best.rel;
}


function runAnalyzer(
    serverDll: string,
    files: vscode.Uri[],
    token: vscode.CancellationToken
): Promise<Violation[]> {
    return new Promise((resolve, reject) => {
        const proc = spawn('dotnet', [serverDll], { windowsHide: true });
        let stdout = '';
        let stderr = '';

        const cancellation = token.onCancellationRequested(() => {
            proc.kill();
            reject(new vscode.CancellationError());
        });

        proc.stdout.setEncoding('utf8');
        proc.stderr.setEncoding('utf8');
        proc.stdout.on('data', chunk => (stdout += chunk));
        proc.stderr.on('data', chunk => (stderr += chunk));

        proc.on('error', (err: NodeJS.ErrnoException) => {
            cancellation.dispose();
            reject(
                err.code === 'ENOENT'
                    ? new Error('"dotnet" was not found on PATH. Install the .NET runtime.')
                    : err
            );
        });

        proc.on('close', code => {
            cancellation.dispose();
            logRun(files.length, code, stderr);

            if (code !== 0) {
                reject(new Error(firstLine(stderr) ?? `Analyzer exited with code ${code}.`));
                return;
            }
            try {
                resolve(parseViolations(stdout));
            } catch (e) {
                const reason = e instanceof Error ? e.message : String(e);
                reject(new Error(`Could not read analyzer output (${reason}). Is something besides the JSON result writing to stdout?`));
            }
        });

        // If the analyzer exits before reading stdin, writing fails with EPIPE. The 'close'
        // handler above reports the real cause from stderr, so this error is ignored.
        proc.stdin.on('error', () => {});

        // Paths go over stdin, not as arguments (Windows limits command lines to ~32K characters).
        proc.stdin.end(JSON.stringify({ files: files.map(f => f.fsPath) }));
    });
}

function parseViolations(stdout: string): Violation[] {
    const data: unknown = JSON.parse(stdout);
    if (!Array.isArray(data)) {
        throw new Error('expected a JSON array');
    }
    return data as Violation[];
}

function logRun(fileCount: number, code: number | null, stderr: string): void {
    output.appendLine(`[${new Date().toLocaleTimeString()}] Analyzed ${fileCount} files, exit code ${code}`);
    if (stderr.trim()) {
        output.appendLine(stderr.trimEnd());
    }
}

function firstLine(text: string): string | undefined {
    return text.split(/\r?\n/).find(line => line.trim())?.trim();
}

// ─── Violations table ───────────────────────────────────────────────────────────

/** Shows the last result as a table in the "DDD Compliance" tab of the bottom panel. */
class ViolationsViewProvider implements vscode.WebviewViewProvider {
    private view?: vscode.WebviewView;
    private violations: Violation[] = [];
    private folders: string[] = [];
    private fileCount = 0;

    resolveWebviewView(view: vscode.WebviewView): void {
        this.view = view;
        view.webview.options = { enableScripts: true };
        view.webview.html = getTableHtml(view.webview);

        // The page asks for the data when it has loaded, which also happens again
        // after the panel was hidden and shown, so the table is never empty by accident.
        view.webview.onDidReceiveMessage(message => {
            if (message?.type === 'ready') {
                this.post();
            } else if (message?.type === 'open') {
                this.open(message.file, message.line);
            }
        });
        view.onDidDispose(() => (this.view = undefined));
    }

    show(violations: Violation[], folders: string[], fileCount: number): void {
        this.violations = violations;
        this.folders = folders;
        this.fileCount = fileCount;
        this.post();
    }

    async reveal(): Promise<void> {
        if (this.view) {
            this.view.show(true);
        } else {
            // Opens the panel tab; resolveWebviewView runs and the page then asks for the data.
            await vscode.commands.executeCommand(`${VIEW_ID}.focus`);
        }
    }

    /** Opens a file from the table at its line. Only files that are in the current result are opened. */
    private async open(file: string, line: number | null): Promise<void> {
        if (!this.violations.some(v => v.file === file)) {
            return;
        }
        const position = new vscode.Position(Math.max(0, (line ?? 1) - 1), 0);
        try {
            await vscode.window.showTextDocument(vscode.Uri.file(file), {
                selection: new vscode.Range(position, position),
                preview: true,
            });
        } catch (error) {
            const reason = error instanceof Error ? error.message : String(error);
            vscode.window.showErrorMessage(`Could not open ${file}: ${reason}`);
        }
    }

    private post(): void {
        if (!this.view) {
            return;
        }
        this.view.description = `${this.violations.length} violation(s)`;
        this.view.webview.postMessage({
            type: 'violations',
            folder: this.folders.length === 1
                ? this.folders[0]
                : `${this.folders.length} folders (${this.folders.map(f => path.basename(f)).join(', ')})`,
            folderList: this.folders,
            fileCount: this.fileCount,
            // the table shows paths relative to the checked folders; the full path is kept for opening
            violations: this.violations.map(v => ({
                ...v,
                relativeFile: v.file ? displayPath(v.file, this.folders) : null,
            })),
        });
    }
}

function getTableHtml(webview: vscode.Webview): string {
    const nonce = getNonce();
    return /* html */ `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta http-equiv="Content-Security-Policy"
      content="default-src 'none'; style-src ${webview.cspSource} 'unsafe-inline'; script-src 'nonce-${nonce}';">
<style>
    body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size);
           color: var(--vscode-foreground); padding: 0 12px 12px; margin: 0; }
    .toolbar { position: sticky; top: 0; z-index: 2; display: flex; gap: 12px; align-items: center;
               padding: 8px 0; background: var(--vscode-panel-background, var(--vscode-editor-background)); }
    input { flex: 0 1 300px; padding: 3px 6px; color: var(--vscode-input-foreground);
            background: var(--vscode-input-background); border: 1px solid var(--vscode-input-border, transparent); }
    input:focus { outline: 1px solid var(--vscode-focusBorder); }
    .status { color: var(--vscode-descriptionForeground); }
    table { width: 100%; border-collapse: collapse; table-layout: fixed; }
    th, td { text-align: left; vertical-align: top; padding: 4px 8px; overflow-wrap: anywhere;
             border-bottom: 1px solid var(--vscode-panel-border, rgba(128, 128, 128, 0.35)); }
    th { position: sticky; z-index: 1; cursor: pointer; user-select: none; font-weight: 600;
         background: var(--vscode-panel-background, var(--vscode-editor-background)); }
    th .arrow { opacity: 0.7; }
    tbody tr:hover td { background: var(--vscode-list-hoverBackground); }
    td.constraint { font-family: var(--vscode-editor-font-family); }
    td.line { text-align: right; font-variant-numeric: tabular-nums; }
    tbody tr.clickable { cursor: pointer; }
    tbody tr.clickable td.file { color: var(--vscode-textLink-foreground); }
    th { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    th[data-key="line"] { text-align: right; }
    col.class { width: 13%; } col.constraint { width: 9%; } col.description { width: 20%; }
    col.file { width: 15%; } col.line { width: 6%; }
</style>
</head>
<body>
<div class="toolbar">
    <input id="filter" placeholder="Filter by class, constraint, file or text…" aria-label="Filter">
    <span id="status" class="status">Run “DDD: Check Compliance” to see violations here.</span>
</div>
<table>
    <colgroup><col class="class"><col class="constraint"><col class="description"><col><col class="file"><col class="line"></colgroup>
    <thead><tr>
        <th data-key="className">Class <span class="arrow"></span></th>
        <th data-key="constraint">Constraint <span class="arrow"></span></th>
        <th data-key="message">Description <span class="arrow"></span></th>
        <th data-key="detail">Detail <span class="arrow"></span></th>
        <th data-key="file">File <span class="arrow"></span></th>
        <th data-key="line">Line <span class="arrow"></span></th>
    </tr></thead>
    <tbody id="rows"></tbody>
</table>
<script nonce="${nonce}">
    const vscode = acquireVsCodeApi();
    const rows = document.getElementById('rows');
    const status = document.getElementById('status');
    const filter = document.getElementById('filter');
    const toolbar = document.querySelector('.toolbar');
    const headers = document.querySelectorAll('th');

    let result = null;
    let sortKey = 'constraint';
    let ascending = true;

    const shortConstraint = c => String(c).replace('CONSTRAINT_', '');      // "CONSTRAINT_C4" -> "C4"
    const constraintNumber = c => parseInt(shortConstraint(c).replace(/\\D/g, ''), 10) || 0;

    function sortValue(v, key) {
        if (key === 'constraint') return constraintNumber(v.constraint);
        if (key === 'file') return v.relativeFile;
        return v[key];
    }

    function compare(a, b) {
        const x = sortValue(a, sortKey), y = sortValue(b, sortKey);
        if (x == null || y == null) return (x == null) - (y == null);   // empty cells always last
        let diff = typeof x === 'number' && typeof y === 'number' ? x - y : String(x).localeCompare(String(y));
        if (diff === 0 && sortKey === 'file') diff = (a.line ?? 0) - (b.line ?? 0);   // same file: by line
        return ascending ? diff : -diff;
    }

    function cell(text, className) {
        const td = document.createElement('td');
        td.textContent = text ?? '';
        if (className) td.className = className;
        return td;
    }

    function render() {
        headers.forEach(th => {
            th.style.top = toolbar.offsetHeight + 'px';
            th.querySelector('.arrow').textContent = th.dataset.key === sortKey ? (ascending ? '▲' : '▼') : '';
        });
        rows.replaceChildren();
        if (!result) return;

        const query = filter.value.trim().toLowerCase();
        const shown = result.violations
            .filter(v => !query || [v.className, shortConstraint(v.constraint), v.message, v.detail, v.relativeFile]
                .some(text => String(text ?? '').toLowerCase().includes(query)))
            .sort(compare);

        for (const v of shown) {
            const tr = document.createElement('tr');
            const fileCell = cell(v.relativeFile, 'file');
            if (v.file) fileCell.title = v.file;
            tr.append(cell(v.className), cell(shortConstraint(v.constraint), 'constraint'), cell(v.message), cell(v.detail),
                      fileCell, cell(v.line, 'line'));
            if (v.file) {
                // click a row to open its file at that line
                tr.className = 'clickable';
                tr.addEventListener('click', () => vscode.postMessage({ type: 'open', file: v.file, line: v.line }));
            }
            rows.append(tr);
        }

        const total = result.violations.length;
        status.title = (result.folderList || []).join('\\n');   // hover shows every checked folder
        status.textContent = total === 0
            ? 'No violations found in ' + result.fileCount + ' files of ' + result.folder
            : (shown.length === total ? total : shown.length + ' of ' + total) + ' violation(s) in '
              + result.fileCount + ' files of ' + result.folder;
    }

    headers.forEach(th => th.addEventListener('click', () => {
        ascending = th.dataset.key === sortKey ? !ascending : true;
        sortKey = th.dataset.key;
        render();
    }));
    filter.addEventListener('input', render);

    window.addEventListener('message', event => {
        if (event.data?.type === 'violations') {
            result = event.data;
            render();
        }
    });

    render();
    vscode.postMessage({ type: 'ready' });
</script>
</body>
</html>`;
}

function getNonce(): string {
    const chars = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789';
    let nonce = '';
    for (let i = 0; i < 32; i++) {
        nonce += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    return nonce;
}