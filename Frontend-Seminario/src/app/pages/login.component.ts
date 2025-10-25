import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../services/auth.service';
import { Router } from '@angular/router';

@Component({
  standalone: true,
  selector: 'app-login',
  imports: [CommonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, FormsModule],
  template: `
  <div style="display:flex;justify-content:center;margin-top:48px">
    <mat-card style="width:420px">
      <h2>Ingresar</h2>
      <form (ngSubmit)="submit()">
        <mat-form-field appearance="outline" style="width:100%">
          <mat-label>Usuario</mat-label>
          <input matInput name="username" [(ngModel)]="username" required>
        </mat-form-field>
        <mat-form-field appearance="outline" style="width:100%">
          <mat-label>Contraseña</mat-label>
          <input matInput type="password" name="password" [(ngModel)]="password" required>
        </mat-form-field>
        <button mat-raised-button color="primary" style="width:100%">Entrar</button>
      </form>
    </mat-card>
  </div>
  `
})
export class LoginComponent {
  username='admin'; password='Admin123!';
  constructor(private auth: AuthService, private router: Router){}
  submit(){
    this.auth.login(this.username, this.password).subscribe({
      next: r => { this.auth.saveToken(r.token); this.router.navigate(['/devices']); },
      error: _ => {}
    });
  }
}
