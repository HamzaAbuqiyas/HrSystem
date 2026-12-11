import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Asset, AssetAssignment, AssetStatus, AssetType, Employee, LookupItem } from '../core/models';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-assets',
  imports: [FormsModule, DatePipe, IconComponent],
  template: `
    <div class="page-head">
      <div><h2>{{ auth.isAdmin() ? 'Assets' : 'My equipment' }}</h2>
        <p>{{ auth.isAdmin() ? 'Company equipment and who has it. When someone leaves, their equipment is returned automatically.' : 'Company equipment assigned to you.' }}</p></div>
      @if (auth.isAdmin()) { <button (click)="showNew.set(!showNew())"><app-icon name="plus" [size]="16" /> Add asset</button> }
    </div>

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (auth.isAdmin()) {
      <div class="stats">
        <div class="stat"><span class="stat-icon"><app-icon name="laptop" /></span><div><span class="stat-label">Total</span><b class="stat-value">{{ assets().length }}</b></div></div>
        <div class="stat"><span class="stat-icon green"><app-icon name="user" /></span><div><span class="stat-label">Assigned</span><b class="stat-value">{{ count('Assigned') }}</b></div></div>
        <div class="stat"><span class="stat-icon amber"><app-icon name="check" /></span><div><span class="stat-label">Available</span><b class="stat-value">{{ count('Available') }}</b></div></div>
        <div class="stat"><span class="stat-icon rose"><app-icon name="clock" /></span><div><span class="stat-label">In repair</span><b class="stat-value">{{ count('InRepair') }}</b></div></div>
      </div>

      @if (showNew()) {
        <form class="card" (ngSubmit)="create()">
          <h3>New asset</h3>
          <div class="row">
            <label>Type <select name="type" [(ngModel)]="form.type">@for (t of types(); track t.id) { <option [value]="t.name">{{ t.name }}</option> }</select></label>
            <label>Model <input name="model" [(ngModel)]="form.model" required maxlength="100" placeholder="Dell Latitude 7450" /></label>
            <label>Serial number <input name="sn" [(ngModel)]="form.serialNumber" required maxlength="100" /></label>
          </div>
          <div class="row">
            <label>Purchase date <input name="pd" type="date" [(ngModel)]="form.purchaseDate" /></label>
            <label>Cost ($) <input name="cost" type="number" min="0" [(ngModel)]="form.purchaseCost" /></label>
          </div>
          <div class="row-end"><button type="button" class="ghost" (click)="showNew.set(false)">Cancel</button><button type="submit">Add</button></div>
        </form>
      }

      <div class="toolbar">
        <input placeholder="Search tag, model, serial or person…" [ngModel]="search()" (ngModelChange)="search.set($event)" />
        <select [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
          <option value="">All statuses</option>@for (s of statuses; track s) { <option [value]="s">{{ label(s) }}</option> }
        </select>
      </div>
    }

    <table>
      <thead><tr><th>Tag</th><th>Type</th><th>Model</th><th>Serial</th><th>Status</th><th>Assigned to</th>@if (auth.isAdmin()) { <th></th> }</tr></thead>
      <tbody>
        @for (a of visible(); track a.id) {
          <tr>
            <td><b>{{ a.tag }}</b></td><td>{{ a.type }}</td><td>{{ a.model }}</td><td class="mono">{{ a.serialNumber }}</td>
            <td><span [class]="badge(a.status)">{{ label(a.status) }}</span></td>
            <td>@if (a.assignedToName) { {{ a.assignedToName }} <br /><small class="muted">since {{ a.assignedAtUtc | date: 'MMM d, y' }}</small> }</td>
            @if (auth.isAdmin()) {
              <td class="actions">
                @if (assigning() === a.id) {
                  <select [(ngModel)]="assignTo" aria-label="Employee">
                    @for (e of employees(); track e.id) { <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option> }
                  </select>
                  <button class="small" (click)="assign(a)">Assign</button><button class="small ghost" (click)="assigning.set(null)">Cancel</button>
                } @else {
                  @switch (a.status) {
                    @case ('Available') { <button class="small" (click)="assigning.set(a.id)">Assign</button>
                      <button class="small ghost" (click)="setStatus(a, 'InRepair')">Repair</button> }
                    @case ('Assigned') { <button class="small secondary" (click)="giveBack(a)">Return</button> }
                    @case ('InRepair') { <button class="small secondary" (click)="setStatus(a, 'Available')">Repaired</button>
                      <button class="small ghost" (click)="setStatus(a, 'Retired')">Retire</button> }
                  }
                  <button class="small ghost" (click)="toggleHistory(a)">History</button>
                }
              </td>
            }
          </tr>
          @if (historyOf() === a.id) {
            <tr class="sub"><td colspan="7">
              @for (h of history(); track h.id) {
                <div>{{ h.employeeName }}: {{ h.assignedAtUtc | date: 'MMM d, y' }} → {{ h.returnedAtUtc ? (h.returnedAtUtc | date: 'MMM d, y') : 'now' }}
                  @if (h.returnNote) { <small class="muted"> · {{ h.returnNote }}</small> }</div>
              } @empty { <span class="muted">Never assigned.</span> }
            </td></tr>
          }
        } @empty { <tr><td colspan="7" class="empty">{{ auth.isAdmin() ? 'No assets.' : 'No equipment assigned to you.' }}</td></tr> }
      </tbody>
    </table>
  `,
})
export class AssetsPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly types = signal<LookupItem[]>([]); // admin-managed list (Settings)
  readonly statuses: AssetStatus[] = ['Available', 'Assigned', 'InRepair', 'Retired'];

  readonly assets = signal<Asset[]>([]);
  readonly employees = signal<Employee[]>([]);
  readonly search = signal('');
  readonly statusFilter = signal('');
  readonly showNew = signal(false);
  readonly assigning = signal<string | null>(null);
  readonly historyOf = signal<string | null>(null);
  readonly history = signal<AssetAssignment[]>([]);
  readonly message = signal('');
  readonly error = signal('');
  assignTo = '';
  form = { type: '' as AssetType, model: '', serialNumber: '', purchaseDate: null as string | null, purchaseCost: null as number | null };

  readonly visible = computed(() => {
    const q = this.search().toLowerCase();
    return this.assets().filter(a => (!this.statusFilter() || a.status === this.statusFilter())
      && (!q || [a.tag, a.model, a.serialNumber, a.assignedToName ?? ''].some(v => v.toLowerCase().includes(q))));
  });

  async ngOnInit() {
    if (this.auth.isAdmin()) {
      this.employees.set(await this.api.employees());
      this.types.set(await this.api.lookups('assets', 'AssetType'));
      this.form.type = this.types()[0]?.name ?? '';
    }
    await this.load();
  }

  count(s: AssetStatus) { return this.assets().filter(a => a.status === s).length; }
  label(s: AssetStatus) { return s === 'InRepair' ? 'In repair' : s; }
  badge(s: AssetStatus) { return 'badge ' + ({ Available: 'approved', Assigned: 'info', InRepair: 'pending', Retired: 'rejected' })[s]; }

  create() { return this.run(() => this.api.createAsset(this.form), 'Asset added.', () => { this.showNew.set(false); this.form.model = ''; this.form.serialNumber = ''; }); }
  assign(a: Asset) {
    const e = this.employees().find(x => x.id === this.assignTo);
    if (!e) { this.error.set('Choose an employee.'); return; }
    return this.run(() => this.api.assignAsset(a.id, e.id, `${e.firstName} ${e.lastName}`), `${a.tag} assigned to ${e.firstName}.`);
  }
  giveBack(a: Asset) { return this.run(() => this.api.returnAsset(a.id, prompt('Return note (optional):') || null), `${a.tag} returned.`); }
  setStatus(a: Asset, s: AssetStatus) { return this.run(() => this.api.setAssetStatus(a.id, s), `${a.tag}: ${this.label(s)}.`); }
  async toggleHistory(a: Asset) {
    if (this.historyOf() === a.id) { this.historyOf.set(null); return; }
    this.history.set(await this.api.assetHistory(a.id)); this.historyOf.set(a.id);
  }

  private async run(action: () => Promise<unknown>, success: string, after?: () => void) {
    this.error.set(''); this.message.set('');
    try { await action(); this.message.set(success); this.assigning.set(null); after?.(); await this.load(); }
    catch (e) { this.error.set(errorMessage(e)); }
  }
  private async load() {
    try { this.assets.set(this.auth.isAdmin() ? await this.api.assets() : await this.api.myAssets()); }
    catch (e) { this.error.set(errorMessage(e)); }
  }
}
