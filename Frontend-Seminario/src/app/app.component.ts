import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from './services/auth.service';
import { NgIf, Location } from '@angular/common';
import { Router } from '@angular/router';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, MatToolbarModule, MatButtonModule, MatIconModule, NgIf],
  template: `
  <mat-toolbar color="primary">
    <button *ngIf="showBack" mat-icon-button (click)="back()">
      <mat-icon>arrow_back</mat-icon>
    </button>
    <span>RedDiff</span>
    <span class="toolbar-spacer"></span>
    <button *ngIf="auth.isLoggedIn()" mat-button (click)="logout()"><mat-icon>logout</mat-icon> Salir</button>
  </mat-toolbar>
  <div class="container">
    <router-outlet></router-outlet>
  </div>
  `
})
export class AppComponent {
  constructor(public auth: AuthService, private loc: Location, private router: Router) {}
  get showBack(){ return this.router.url !== '/login'; }
  back(){ this.loc.back(); }
  logout(){ this.auth.logout(); }
}
