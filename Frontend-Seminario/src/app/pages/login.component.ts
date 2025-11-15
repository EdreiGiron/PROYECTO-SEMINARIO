import { Component, AfterViewInit, NgZone } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { FormsModule, NgForm } from '@angular/forms';
import { AuthService } from '../services/auth.service';
import { Router } from '@angular/router';

declare global {
  interface Window {
    google: any;
    __appConfig?: { googleClientId?: string };
  }
}

@Component({
  standalone: true,
  selector: 'app-login',
  imports: [CommonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, FormsModule],
  template: `
  <div style="display:flex;justify-content:center;margin-top:48px">
    <mat-card style="width:420px">
      <h2>Ingresar</h2>

      <form #f="ngForm" (ngSubmit)="submit(f)">
        <mat-form-field appearance="outline" style="width:100%">
          <mat-label>Usuario</mat-label>
          <input matInput name="username" [(ngModel)]="username" required>
        </mat-form-field>

        <mat-form-field appearance="outline" style="width:100%">
          <mat-label>Contraseña</mat-label>
          <input matInput type="password" name="password" [(ngModel)]="password" required>
        </mat-form-field>

        <button type="submit" mat-raised-button color="primary"
                style="width:100%;margin-bottom:12px" [disabled]="loading">
          {{ loading ? 'Ingresando...' : 'Entrar' }}
        </button>
      </form>

      <div style="text-align:center;margin:8px 0;color:#666">ó</div>

      <div id="googleBtn" style="display:flex;justify-content:center;min-height:40px"></div>
    </mat-card>
  </div>
  `
})
export class LoginComponent implements AfterViewInit {
  username = ''; password = ''; loading = false;
  private clientId = '';
  private gsiInitialized = false;

  constructor(private auth: AuthService, private router: Router, private zone: NgZone) { }

  submit(f: NgForm) {
    if (f.invalid || this.loading) return;
    this.loading = true;
    this.auth.login(this.username, this.password).subscribe({
      next: r => { this.auth.saveToken(r.token); this.router.navigateByUrl('/devices', { replaceUrl: true }); },
      error: _ => { this.loading = false; }
    });
  }

  async ngAfterViewInit() {
    this.clientId = window.__appConfig?.googleClientId || '';
    await this.waitForGsi();
    this.initAndRenderGsi();
  }

  private async waitForGsi(): Promise<void> {
    const ready = () => !!(window.google?.accounts?.id) && !!this.clientId;
    if (ready()) return;
    await new Promise<void>(res => {
      const start = Date.now();
      const tick = () => (ready() || Date.now() - start > 8000) ? res() : setTimeout(tick, 60);
      tick();
    });
  }

  private initAndRenderGsi() {
    if (!window.google?.accounts?.id || !this.clientId) return;
    if (!this.gsiInitialized) {
      window.google.accounts.id.initialize({
        client_id: this.clientId,
        ux_mode: 'popup',
        auto_select: false,
        callback: (res: any) => this.zone.run(() => this.onGoogleCredential(res?.credential))
      });
      this.gsiInitialized = true;
    }
    const host = document.getElementById('googleBtn');
    if (host && host.childElementCount === 0) {
      window.google.accounts.id.renderButton(host, {
        theme: 'outline',
        size: 'large',
        text: 'signin_with',
        logo_alignment: 'left',
        shape: 'rectangular'
      });
    }
  }

  private onGoogleCredential(idToken: string) {
    if (!idToken) return;
    this.auth.googleLogin(idToken).subscribe({
      next: r => { this.auth.saveToken(r.token); this.router.navigateByUrl('/devices', { replaceUrl: true }); },
      error: e => alert('Login Google falló: ' + (e?.error?.title || e.message))
    });
  }
}
