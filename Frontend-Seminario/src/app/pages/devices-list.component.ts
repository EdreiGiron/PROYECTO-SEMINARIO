import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { DevicesService, Device } from '../services/devices.service';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';

@Component({
  standalone: true,
  selector: 'app-devices-list',
  imports: [
    CommonModule, MatTableModule, MatPaginatorModule, MatButtonModule,
    MatIconModule, RouterLink, MatFormFieldModule, MatInputModule, FormsModule, MatCardModule
  ],
  template: `
  <div style="display:flex; gap:8px; align-items:center; margin-bottom:12px">
    <mat-form-field appearance="outline" style="min-width:260px">
      <mat-label>Buscar</mat-label>
      <input matInput [(ngModel)]="q" (keyup.enter)="load()" placeholder="Nombre, IP, tipo, protocolo o ID">
    </mat-form-field>
    <button mat-raised-button color="primary" (click)="load()">
      <mat-icon>search</mat-icon>
    </button>
    <span class="toolbar-spacer"></span>
    <a mat-raised-button color="accent" [routerLink]="['/devices/new']">
      <mat-icon>add</mat-icon> Nuevo
    </a>
  </div>

  <mat-card class="rd-card">
    <table mat-table [dataSource]="items" class="mat-elevation-z1">
      <ng-container matColumnDef="deviceId"><th mat-header-cell *matHeaderCellDef>ID</th><td mat-cell *matCellDef="let d">{{d.deviceId}}</td></ng-container>
      <ng-container matColumnDef="nombre"><th mat-header-cell *matHeaderCellDef>Nombre</th><td mat-cell *matCellDef="let d">{{d.nombre}}</td></ng-container>
      <ng-container matColumnDef="ip"><th mat-header-cell *matHeaderCellDef>IP</th><td mat-cell *matCellDef="let d">{{d.ipAddress}}</td></ng-container>
      <ng-container matColumnDef="tipo"><th mat-header-cell *matHeaderCellDef>Tipo</th><td mat-cell *matCellDef="let d">{{d.tipo}}</td></ng-container>
      <ng-container matColumnDef="proto"><th mat-header-cell *matHeaderCellDef>Proto</th><td mat-cell *matCellDef="let d">{{d.protocolo}}</td></ng-container>

      <ng-container matColumnDef="acciones">
        <th mat-header-cell *matHeaderCellDef>Acciones</th>
        <td mat-cell *matCellDef="let d" style="white-space:nowrap">
          <a mat-button [routerLink]="['/devices', d.deviceId, 'configs']"><mat-icon>list</mat-icon> Configs</a>
          <a mat-button color="primary" [routerLink]="['/devices', d.deviceId, 'edit']"><mat-icon>edit</mat-icon> Editar</a>
          <button mat-button color="warn" (click)="toggle(d)">{{d.activo?'Deshabilitar':'Habilitar'}}</button>
        </td>
      </ng-container>

      <tr mat-header-row *matHeaderRowDef="displayed"></tr>
      <tr mat-row *matRowDef="let row; columns: displayed;"></tr>
    </table>
  </mat-card>

  <div style="margin-top:8px; display:flex; gap:8px; align-items:center">
    <button mat-button (click)="prev()" [disabled]="page<=1">Prev</button>
    <span>Página {{page}} / {{totalPages()}}</span>
    <button mat-button (click)="next()" [disabled]="page>=totalPages()">Next</button>
  </div>
  `
})
export class DevicesListComponent implements OnInit {
  items: Device[] = [];
  displayed = ['deviceId', 'nombre', 'ip', 'tipo', 'proto', 'acciones'];

  // Paginación
  page = 1;
  pageSize = 10;
  total = 0;

  // Búsqueda
  q = '';
  private readonly MAX_FETCH = 2000;        
  private isClientFiltering = false;
  private filteredItems: Device[] = [];       

  constructor(private ds: DevicesService) { }

  ngOnInit() { this.load(); }


  load() {
    const term = (this.q ?? '').trim();

    if (term.length === 0) {
      this.isClientFiltering = false;
      this.ds.list(this.page, this.pageSize, '')
        .subscribe(r => { this.items = r.items; this.total = r.total; });
      return;
    }
    this.isClientFiltering = true;
    this.page = 1;

    this.ds.list(1, this.MAX_FETCH, '')
      .subscribe(r => {
        const ql = term.toLowerCase();
        this.filteredItems = (r.items ?? []).filter((d: { nombre: any; ipAddress: any; tipo: any; protocolo: any; deviceId: any; }) => {
          const nombre = (d.nombre ?? '').toLowerCase();
          const ip = (d.ipAddress ?? '').toLowerCase();
          const tipo = (d.tipo ?? '').toLowerCase();
          const proto = (d.protocolo ?? '').toLowerCase();
          const idStr = String(d.deviceId ?? '');
          return (
            nombre.includes(ql) ||
            ip.includes(ql) ||
            tipo.includes(ql) ||
            proto.includes(ql) ||
            idStr.includes(ql)
          );
        });
        this.total = this.filteredItems.length;
        this.items = this.filteredItems.slice(0, this.pageSize);
      });
  }

  private applyClientPage() {
    const start = (this.page - 1) * this.pageSize;
    this.items = this.filteredItems.slice(start, start + this.pageSize);
  }

  totalPages() {
    return Math.max(1, Math.ceil(this.total / this.pageSize));
  }

  next() {
    if (this.page < this.totalPages()) {
      this.page++;
      if (this.isClientFiltering) this.applyClientPage();
      else this.load();
    }
  }

  prev() {
    if (this.page > 1) {
      this.page--;
      if (this.isClientFiltering) this.applyClientPage();
      else this.load();
    }
  }

  toggle(d: Device) {
    const fn = d.activo ? this.ds.disable(d.deviceId) : this.ds.enable(d.deviceId);
    fn.subscribe(_ => this.load());
  }
}
