import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { ActivatedRoute, Router } from '@angular/router';
import { DevicesService, Device } from '../services/devices.service';

@Component({
  standalone: true,
  selector: 'app-device-create',
  imports: [
    CommonModule, FormsModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatCardModule
  ],
  template: `
  <h2>{{ isEdit ? 'Editar dispositivo' : 'Nuevo dispositivo' }}</h2>

  <mat-card class="rd-card">
    <form (ngSubmit)="save()">
      <div class="rd-grid">

      <mat-form-field appearance="outline">
          <mat-label>Nombre*</mat-label>
          <input matInput [(ngModel)]="m.nombre" name="nombre" required placeholder="Alias legible del equipo">
          <mat-hint>Ej.: Router Sucursal Centro</mat-hint>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>IP*</mat-label>
          <input matInput [(ngModel)]="m.ipAddress" name="ipAddress" required placeholder="192.168.56.101">
          <mat-hint>Dirección IP de gestión del dispositivo</mat-hint>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Tipo</mat-label>
          <mat-select [(ngModel)]="m.tipo" name="tipo">
            <mat-option value="Router">Router</mat-option>
            <mat-option value="Switch">Switch</mat-option>
            <mat-option value="Firewall">Firewall</mat-option>
            <mat-option value="Access Point">Access Point</mat-option>
            <mat-option value="Otro">Otro</mat-option>
          </mat-select>
          <mat-hint>Informativo</mat-hint>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Protocolo</mat-label>
          <mat-select [(ngModel)]="m.protocolo" name="protocolo" (selectionChange)="onProtocolChange()">
            <mat-option value="SSH">SSH</mat-option>
            <mat-option value="Telnet">Telnet</mat-option>
          </mat-select>
          <mat-hint>Metodo de conexión del equipo</mat-hint>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Puerto</mat-label>
          <input matInput type="number" [(ngModel)]="m.puerto" name="puerto" placeholder="22 / 23">
          <mat-hint>22 para SSH, 23 para Telnet (Segun config del dispositivo)</mat-hint>
        </mat-form-field>

        <mat-form-field appearance="outline">
  <mat-label>Usuario</mat-label>
  <input matInput [(ngModel)]="m.usernameDev" name="usernameDev" placeholder="admin">
  <mat-hint class="rd-hint">
    Cuenta del equipo para iniciar sesión (VTY/SSH). Si tu acceso es por llave SSH, coloca igual el usuario correspondiente.
  </mat-hint>
</mat-form-field>

<mat-form-field appearance="outline">
  <mat-label>Password</mat-label>
  <input matInput type="password" [(ngModel)]="m.passwordDev" name="passwordDev" placeholder="••••••••">
  <mat-hint class="rd-hint">
    Contraseña del usuario anterior. Si usas llave SSH y no requiere password, deja este campo vacío.
  </mat-hint>
</mat-form-field>

<mat-form-field appearance="outline">
  <mat-label>Enable</mat-label>
  <input matInput type="password" [(ngModel)]="m.enablePassword" name="enablePassword" placeholder="••••••••">
  <mat-hint class="rd-hint">
    Clave para entrar al <strong>modo privilegiado (#)</strong>. Úsala solo si tras iniciar sesión debes ejecutar <code>enable</code> para comandos como <code>show running-config</code>. Si ya entras con <strong>#</strong> o no aplica, déjalo vacío.
  </mat-hint>
</mat-form-field>

      </div>

      <div style="margin-top:12px; display:flex; gap:8px">
        <button mat-raised-button color="primary">{{ isEdit ? 'Guardar cambios' : 'Guardar' }}</button>
        <button mat-button type="button" (click)="cancel()">Cancelar</button>
      </div>
    </form>
  </mat-card>
  `
})
export class DeviceCreateComponent implements OnInit {
  isEdit = false;
  id?: number;

  m: any = {
    nombre: '', ipAddress: '',
    tipo: 'Router', protocolo: 'SSH', puerto: 22,
    usernameDev: '', passwordDev: '', enablePassword: ''
  };

  constructor(private ds: DevicesService, private router: Router, private route: ActivatedRoute) { }

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    this.isEdit = !!idParam;

    if (this.isEdit) {
      this.id = Number(idParam);

      this.ds.getById(this.id).subscribe((raw: any) => {
        const d: Device = (raw?.body ?? raw) as Device;

        this.m = {
          nombre: d?.nombre ?? '',
          ipAddress: d?.ipAddress ?? '',
          tipo: d?.tipo ?? 'Router',
          protocolo: d?.protocolo ?? 'SSH',
          puerto: (d?.puerto != null) ? d.puerto : ((d?.protocolo === 'Telnet') ? 23 : 22),
          usernameDev: (d as any)?.usernameDev ?? '',
          passwordDev: '',
          enablePassword: ''
        };
      });
    }
  }


  onProtocolChange() {
    this.m.puerto = this.m.protocolo === 'Telnet' ? 23 : 22;
  }

  save() {
    const body = { ...this.m };
    if (this.isEdit && this.id) {
      this.ds.update(this.id, body).subscribe(() => this.router.navigate(['/devices']));
    } else {
      this.ds.create(body).subscribe(() => this.router.navigate(['/devices']));
    }
  }

  cancel() { this.router.navigate(['/devices']); }
}
