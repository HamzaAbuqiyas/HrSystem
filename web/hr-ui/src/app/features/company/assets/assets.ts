import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Asset, AssetAssignment, AssetStatus, AssetType, Employee, LookupItem } from '../../../core/models';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { StatCardComponent } from '../../../shared/stat-card/stat-card';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-assets',
  imports: [PageHeaderComponent, StatCardComponent, AlertsComponent, FormsModule, DatePipe, IconComponent],
  templateUrl: './assets.html',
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
