// forbidden.component.ts
import { Component } from '@angular/core';
@Component({
    standalone: true,
    selector: 'app-forbidden',
    template: `
  <div style="display:flex;justify-content:center;margin-top:48px">
    <div style="max-width:560px;text-align:center">
      <h2>Acceso denegado</h2>
      <p>No tienes permisos para ver esta sección. Pide a un administrador que te otorgue rol Admin.</p>
    </div>
  </div>`
})
export class ForbiddenComponent { }
