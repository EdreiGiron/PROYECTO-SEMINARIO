import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ConfigsService } from '../services/configs.service';
import { firstValueFrom } from 'rxjs';

declare global {
    interface Window { require: any; monaco: any; }
}

@Component({
    standalone: true,
    selector: 'app-compare-pro',
    imports: [CommonModule, FormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
    template: `
  <h2>Comparar configuraciones del dispositivo {{deviceId}}</h2>
  <form (ngSubmit)="loadDiff()" style="display:flex; gap:12px; align-items:center; flex-wrap:wrap">
    <mat-form-field appearance="outline">
      <mat-label>Config 1 ID</mat-label>
      <input matInput [(ngModel)]="c1" name="c1" required>
    </mat-form-field>
    <mat-form-field appearance="outline">
      <mat-label>Config 2 ID</mat-label>
      <input matInput [(ngModel)]="c2" name="c2" required>
    </mat-form-field>
    <button mat-raised-button color="primary">Cargar</button>
  </form>
  <div style="display:flex; gap:8px; margin-top:8px">
  <button mat-stroked-button color="primary" type="button" (click)="download('config1', lastLeft)" [disabled]="!lastLeft">Descargar config 1</button>
  <button mat-stroked-button color="primary" type="button" (click)="download('config2', lastRight)" [disabled]="!lastRight">Descargar config 2</button>
</div>

  <div id="diffHost" style="height: 70vh; border: 1px solid #ddd; margin-top: 12px"></div>
  `
})
export class CompareProComponent implements OnInit, OnDestroy {
    deviceId!: number;
    c1!: number; c2!: number;
    lastLeft = ''; lastRight = '';
    private diffEditor: any;

    constructor(private route: ActivatedRoute, private cfgs: ConfigsService) { }

    async ngOnInit() {
        this.deviceId = Number(this.route.snapshot.paramMap.get('id'));

        const w = window as any;
        if (w.require) {
            await new Promise<void>(resolve => w.require(['vs/editor/editor.main'], () => resolve()));
        }
    }

    ngOnDestroy() {
        if (this.diffEditor) this.diffEditor.dispose();
    }

    async loadDiff() {
        const [a, b]: any[] = await Promise.all([
            firstValueFrom(this.cfgs.get(this.deviceId, Number(this.c1)) as any),
            firstValueFrom(this.cfgs.get(this.deviceId, Number(this.c2)) as any),
        ]);

        const left = a?.contenido ?? '';
        const right = b?.contenido ?? '';

        const host = document.getElementById('diffHost')!;
        if (this.diffEditor) this.diffEditor.dispose();

        const monaco = (window as any).monaco;
        this.diffEditor = monaco.editor.createDiffEditor(host, {
            theme: 'vs',
            readOnly: true,
            originalEditable: false,
            renderSideBySide: true,
            automaticLayout: true,
            minimap: { enabled: false }
        });

        const original = monaco.editor.createModel(left, 'plaintext');
        const modified = monaco.editor.createModel(right, 'plaintext');
        this.lastLeft = left; this.lastRight = right;
        this.diffEditor.setModel({ original, modified });
    }

    download(name: string, text: string) {
        if (!text) return;
        const blob = new Blob([text], { type: 'text/plain;charset=utf-8' });
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = `${name}.txt`;
        a.click();
        URL.revokeObjectURL(a.href);
    }

}
