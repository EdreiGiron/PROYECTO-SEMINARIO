import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { FormsModule } from '@angular/forms';
import { ConfigsService } from '../services/configs.service';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';

@Component({
  standalone: true,
  selector: 'app-configs-list',
  imports: [CommonModule, RouterLink, MatTableModule, MatButtonModule, MatInputModule, MatFormFieldModule, FormsModule, MatCardModule, MatTabsModule],
  template: `
  <h2>Configs del dispositivo {{deviceId}}</h2>

  <mat-tab-group>
    <mat-tab label="Capturar (SSH/Telnet)">
      <div style="margin:12px 0">
        <button mat-raised-button color="primary" (click)="capture()">Capturar ahora</button>
      </div>
    </mat-tab>

    <mat-tab label="Comparar">
      <div style="margin:12px 0">
        <a mat-raised-button color="primary" style="margin-left:8px" [routerLink]="['/devices', deviceId, 'compare-pro']">Comparador de Configuraciones</a>
      </div>
    </mat-tab>
  </mat-tab-group>

  <mat-card class="rd-card">
    <table mat-table [dataSource]="items" class="mat-elevation-z1">
      <ng-container matColumnDef="id"><th mat-header-cell *matHeaderCellDef>ID</th><td mat-cell *matCellDef="let c">{{c.configId}}</td></ng-container>
      <ng-container matColumnDef="fecha"><th mat-header-cell *matHeaderCellDef>Fecha</th><td mat-cell *matCellDef="let c">{{c.fechaCaptura | date:'short'}}</td></ng-container>
      <ng-container matColumnDef="hash"><th mat-header-cell *matHeaderCellDef>Hash</th><td mat-cell *matCellDef="let c"><code>{{c.hashSha256}}</code></td></ng-container>
      <ng-container matColumnDef="acciones">
        <th mat-header-cell *matHeaderCellDef>Acciones</th>
        <td mat-cell *matCellDef="let c">
          <button mat-button (click)="view(c.configId)">Ver</button>
          <button mat-button (click)="baseline(c.configId)">Baseline</button>
          <button mat-button (click)="download(c.configId)">Descargar</button>
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="displayed"></tr>
      <tr mat-row *matRowDef="let row; columns: displayed;"></tr>
    </table>
  </mat-card>

  <mat-card *ngIf="viewText" class="rd-card">
    <div style="display:flex;align-items:center;gap:8px">
      <h3 style="margin:0">Contenido</h3>
      <button mat-stroked-button color="primary" (click)="download(currentViewId)">Descargar</button>
    </div>
    <pre class="diff-line diff-equal">{{viewText}}</pre>
  </mat-card>

  <mat-card *ngIf="baselineResult" class="rd-card">
    <h3>Baseline</h3>
    <div *ngFor="let r of baselineResult.results">
      <span [style.color]="r.cumple ? 'green':'crimson'">●</span>
      {{r.description}} — <strong>{{r.cumple ? 'Cumple':'No cumple'}}</strong>
    </div>
  </mat-card>
`
})
export class ConfigsListComponent implements OnInit {
  deviceId!: number;
  items: any[] = [];
  displayed = ['id', 'fecha', 'hash', 'acciones'];
  page = 1; pageSize = 10;
  importShow = false; importText = '';
  viewText = '';
  baselineResult: any = null;

  constructor(private route: ActivatedRoute, private cfgs: ConfigsService) { }
  ngOnInit() {
    this.deviceId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }
  load() { this.cfgs.list(this.deviceId, this.page, this.pageSize).subscribe(r => this.items = r.items); }
  capture() { this.cfgs.capture(this.deviceId).subscribe(_ => this.load()); }
  importConfig() { this.cfgs.import(this.deviceId, this.importText).subscribe(_ => { this.importText = ''; this.importShow = false; this.load(); }); }
  baseline(cid: number) { this.cfgs.baseline(cid).subscribe(r => this.baselineResult = r); }
  currentViewId: number | null = null;

  view(cid: number) {
    this.currentViewId = cid;
    this.cfgs.get(this.deviceId, cid).subscribe((r: any) => this.viewText = r.contenido);
  }

  download(cid: number | null) {
    if (cid == null) return;
    this.cfgs.get(this.deviceId, cid).subscribe((r: any) => {
      this.downloadTxt(`device_${this.deviceId}_config_${cid}.txt`, r.contenido ?? '');
    });
  }

  private downloadTxt(filename: string, text: string) {
    const blob = new Blob([text], { type: 'text/plain;charset=utf-8' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = filename;
    a.click();
    URL.revokeObjectURL(a.href);
  }


}
