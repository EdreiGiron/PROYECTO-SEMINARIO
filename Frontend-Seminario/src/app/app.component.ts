import { Component } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { NgIf } from '@angular/common';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from './services/auth.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, MatToolbarModule, MatButtonModule, MatIconModule, NgIf],
  styles: [`
    .spacer { flex: 1 1 auto; }
    .brand-btn { color: #fff; font-weight: 600; letter-spacing:.2px }
    .container { padding: 16px; }
  `],
  template: `
  <mat-toolbar color="primary">
    <!-- Volver -->
    <button *ngIf="showBack" mat-icon-button (click)="back()">
      <mat-icon>arrow_back</mat-icon>
    </button>

    <!-- Marca -->
    <button *ngIf="showHome" mat-icon-button (click)="goHome()">
      <mat-icon>router</mat-icon>&nbsp;RedDiff
    </button>

    <span class="spacer"></span>

    <!-- Acceso solo para Admin -->
    <button *ngIf="auth.getRole()==='Admin'" mat-button (click)="goUsers()">
      <mat-icon>group</mat-icon>&nbsp;Usuarios
    </button>

    <button *ngIf="auth.isLoggedIn()" mat-button (click)="logout()">
      <mat-icon>logout</mat-icon>&nbsp;Salir
    </button>
  </mat-toolbar>

  <div class="container">
    <router-outlet></router-outlet>
  </div>
  `
})
export class AppComponent {
  constructor(public auth: AuthService, private router: Router) { }

  get showBack() {
    const url = this.router.url || '';
    return url !== '/login' && url !== '/devices';
  }
  get showHome() {
    const url = this.router.url || '';
    return url !== '/login';
  }

  back() { history.length > 1 ? history.back() : this.goHome(); }
  goHome() { this.router.navigateByUrl('/devices'); }
  goUsers() { this.router.navigateByUrl('/admin/users'); }
  logout() { this.auth.logout(); }
}
