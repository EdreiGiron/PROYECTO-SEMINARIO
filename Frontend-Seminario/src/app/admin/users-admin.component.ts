import { Component, OnInit, signal, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatChipsModule } from '@angular/material/chips';
import { MatSelectModule } from '@angular/material/select';
import { UsersService, UserItem } from '../services/users.service';

@Component({
    standalone: true,
    selector: 'app-users-admin',
    imports: [
        CommonModule, FormsModule,
        MatCardModule, MatFormFieldModule, MatInputModule,
        MatButtonModule, MatTableModule, MatChipsModule, MatSelectModule
    ],
    styles: [`
    .toolbar { display:flex; gap:8px; align-items:center; margin-bottom:12px; }
    .grow { flex: 1; }
    .role-admin { background:#e8f5e9; }
    .role-user { background:#e3f2fd; }
    .muted { color:#666; }
    .actions button { margin-right:6px; }
    .nowrap { white-space: nowrap; }
    .small { font-size: 12px; }
  `],
    template: `
  <h2>Administración de usuarios</h2>

  <mat-card>
    <div class="toolbar">
      <mat-form-field class="grow" appearance="outline">
        <mat-label>Buscar por usuario o nombre</mat-label>
        <input matInput [(ngModel)]="q" (keyup.enter)="load()" placeholder="ej. @gmail.com o 'juan'">
      </mat-form-field>
      <button mat-raised-button color="primary" (click)="load()">Buscar</button>
      <button mat-button (click)="reset()">Limpiar</button>
    </div>

    <div class="muted small" style="margin-bottom:8px">Total: {{total()}} usuarios</div>

    <div style="overflow:auto">
      <table mat-table [dataSource]="items()">
        <ng-container matColumnDef="user">
          <th mat-header-cell *matHeaderCellDef> Usuario </th>
          <td mat-cell *matCellDef="let u">
            <div class="nowrap"><strong>{{u.username}}</strong></div>
            <div class="muted small">{{u.nombreCompleto || '—'}}</div>
          </td>
        </ng-container>

        <ng-container matColumnDef="role">
          <th mat-header-cell *matHeaderCellDef> Rol </th>
          <td mat-cell *matCellDef="let u">
            <mat-chip-set>
              <mat-chip [ngClass]="u.role === 'Admin' ? 'role-admin' : 'role-user'">
                {{u.role}}
              </mat-chip>
            </mat-chip-set>
          </td>
        </ng-container>

        <ng-container matColumnDef="estado">
          <th mat-header-cell *matHeaderCellDef> Estado </th>
          <td mat-cell *matCellDef="let u">
            <span [style.color]="u.activo ? '#2e7d32' : '#c62828'">
              {{ u.activo ? 'Activo' : 'Inactivo' }}
            </span>
          </td>
        </ng-container>

        <ng-container matColumnDef="acciones">
          <th mat-header-cell *matHeaderCellDef> Acciones </th>
          <td mat-cell *matCellDef="let u" class="actions">
            <button mat-stroked-button color="primary" (click)="toggleRole(u)">
              {{ u.role === 'Admin' ? 'Hacer User' : 'Hacer Admin' }}
            </button>

            <button mat-stroked-button color="warn" *ngIf="u.activo" (click)="deactivate(u)">
              Desactivar
            </button>
            <button mat-stroked-button color="primary" *ngIf="!u.activo" (click)="activate(u)">
              Activar
            </button>
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="cols"></tr>
        <tr mat-row *matRowDef="let row; columns: cols;"></tr>
      </table>
    </div>

    <div style="display:flex; gap:8px; align-items:center; margin-top:12px">
      <span class="muted small">Página {{page()}}</span>
      <button mat-button (click)="prev()" [disabled]="page()<=1">Anterior</button>
      <button mat-button (click)="next()" [disabled]="disableNext()">Siguiente</button>
    </div>
  </mat-card>
  `
})
export class UsersAdminComponent implements OnInit {
    private readonly svc = inject(UsersService);

    cols = ['user', 'role', 'estado', 'acciones'];
    q = '';
    page = signal(1);
    pageSize = signal(20);
    total = signal(0);
    items = signal<UserItem[]>([]);

    ngOnInit() { this.load(); }

    load() {
        this.svc.list(this.page(), this.pageSize(), this.q).subscribe({
            next: (r) => {
                this.total.set(r.total);
                this.items.set(r.items);
            }
        });
    }

    reset() { this.q = ''; this.page.set(1); this.load(); }
    prev() { if (this.page() > 1) { this.page.set(this.page() - 1); this.load(); } }
    next() {
        if (!this.disableNext()) { this.page.set(this.page() + 1); this.load(); }
    }
    disableNext() {
        const p = this.page(), ps = this.pageSize(), t = this.total();
        return (p * ps) >= t;
    }

    toggleRole(u: UserItem) {
        const target = u.role === 'Admin' ? 'User' : 'Admin';
        if (!confirm(`¿Confirmas cambiar el rol de ${u.username} a ${target}?`)) return;
        this.svc.setRole(u.userId, target as any).subscribe({
            next: _ => this.load(),
            error: e => alert(e?.error?.title ?? 'Error cambiando rol')
        });
    }

    deactivate(u: UserItem) {
        if (!confirm(`¿Desactivar a ${u.username}?`)) return;
        this.svc.deactivate(u.userId).subscribe({
            next: _ => this.load(),
            error: e => alert(e?.error?.title ?? 'No se pudo desactivar (¿último Admin?)')
        });
    }

    activate(u: UserItem) {
        this.svc.activate(u.userId).subscribe({
            next: _ => this.load(),
            error: e => alert('No se pudo activar')
        });
    }
}
