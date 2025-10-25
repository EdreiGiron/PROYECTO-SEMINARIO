import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ActivatedRoute, Router } from '@angular/router';
import { DevicesService, Device } from '../services/devices.service';

@Component({
  standalone: true,
  selector: 'app-device-create',
  imports: [
    CommonModule, FormsModule,
    MatFormFieldModule, MatInputModule, MatSelectModule,
    MatButtonModule, MatCardModule, MatTooltipModule
  ],
  styles: [`
    .rd-tip { max-width: 360px; font-size: 12.5px; line-height: 1.35; white-space: normal; }
  `],
  template: `
  <h2>{{ isEdit ? 'Editar dispositivo' : 'Nuevo dispositivo' }}</h2>

  <mat-card class="rd-card">
    <form (ngSubmit)="save()">
      <div class="rd-grid">

        <mat-form-field appearance="outline" [matTooltip]="tips.nombre" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Nombre*</mat-label>
          <input matInput [(ngModel)]="m.nombre" name="nombre" required placeholder="Alias legible del equipo">
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.ip" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>IP*</mat-label>
          <input matInput [(ngModel)]="m.ipAddress" name="ipAddress" required placeholder="192.168.56.101">
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.tipo" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Tipo</mat-label>
          <mat-select [(ngModel)]="m.tipo" name="tipo">
            <mat-option value="Router">Router</mat-option>
            <mat-option value="Switch">Switch</mat-option>
          </mat-select>
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.protocolo" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Protocolo</mat-label>
          <mat-select [(ngModel)]="m.protocolo" name="protocolo" (selectionChange)="onProtocolChange()">
            <mat-option value="SSH">SSH</mat-option>
            <mat-option value="Telnet">Telnet</mat-option>
          </mat-select>
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.puerto" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Puerto</mat-label>
          <input matInput type="number" [(ngModel)]="m.puerto" name="puerto" placeholder="22 / 23">
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.usuario" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Usuario</mat-label>
          <input matInput [(ngModel)]="m.usernameDev" name="usernameDev" placeholder="admin">
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.password" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Password</mat-label>
          <input matInput type="password" [(ngModel)]="m.passwordDev" name="passwordDev" placeholder="••••••••">
        </mat-form-field>

        <mat-form-field appearance="outline" [matTooltip]="tips.enable" matTooltipPosition="above" matTooltipClass="rd-tip">
          <mat-label>Enable</mat-label>
          <input matInput type="password" [(ngModel)]="m.enablePassword" name="enablePassword" placeholder="••••••••">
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

  tips = {
    nombre: 'Alias del equipo. Ej: “Router Sucursal Centro”.',
    ip: 'Dirección IP de gestión del dispositivo.',
    tipo: 'Tipo de dispositivo.',
    protocolo: 'Método de conexión. Recomendado: SSH.',
    puerto: '22 para SSH, 23 para Telnet. Cambia si tu equipo usa otro.',
    usuario: 'Cuenta del equipo para iniciar sesión (VTY/SSH). Si usas llave SSH, coloca igual el usuario correspondiente.',
    password: 'Contraseña del usuario anterior. Si usas llave SSH y no requiere password, déjalo vacío.',
    enable: 'Clave para entrar al modo privilegiado (#). Úsala solo si después de iniciar sesión debes ejecutar “enable”. Si ya entras con # o no aplica, déjalo vacío.'
  };

  m: any = {
    nombre: '', ipAddress: '',
    tipo: '', protocolo: '', puerto: null,
    usernameDev: '', passwordDev: '', enablePassword: ''
  };

  constructor(
    private ds: DevicesService,
    private router: Router,
    private route: ActivatedRoute,
    private cdr: ChangeDetectorRef
  ) { }

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    this.isEdit = !!idParam;

    if (this.isEdit) {
      this.id = Number(idParam);

      this.ds.getById(this.id).subscribe((raw: any) => {
        const d: Device = (raw?.body ?? raw) as Device;

        this.m.nombre = d?.nombre ?? '';
        this.m.ipAddress = d?.ipAddress ?? '';
        this.m.tipo = d?.tipo ?? '';
        this.m.protocolo = d?.protocolo ?? '';
        this.m.puerto = (d?.puerto != null) ? d.puerto : (d?.protocolo === 'Telnet' ? 23 : (d?.protocolo === 'SSH' ? 22 : null));
        this.m.usernameDev = (d as any)?.usernameDev ?? '';
        this.m.passwordDev = '';  
        this.m.enablePassword = '';
        
        this.cdr.detectChanges();
      });
    }
  }

  onProtocolChange() {
    if (this.m.protocolo === 'Telnet') this.m.puerto = 23;
    else if (this.m.protocolo === 'SSH') this.m.puerto = 22;
    else this.m.puerto = null;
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
