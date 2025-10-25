import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ConfigsService } from '../services/configs.service';

@Component({
  standalone: true,
  selector: 'app-compare',
  imports: [CommonModule, FormsModule, MatButtonModule],
  template: `
  <h2>Comparar configs del dispositivo {{deviceId}}</h2>
  <form (ngSubmit)="compare()">
    <div style="display:flex; gap:12px; align-items:center; flex-wrap:wrap">
      <label>Config 1 ID <input [(ngModel)]="c1" name="c1" required style="width:100px"></label>
      <label>Config 2 ID <input [(ngModel)]="c2" name="c2" required style="width:100px"></label>
      <button mat-raised-button color="primary">Comparar</button>
      <button mat-stroked-button color="primary" type="button" (click)="exportDiff()" [disabled]="!lines.length">Exportar diff (.txt)</button>
    </div>
  </form>

  <div *ngIf="lines.length" style="margin-top:12px">
    <div *ngFor="let l of lines" class="diff-line" [ngClass]="{'diff-add': l.type==='add', 'diff-remove': l.type==='remove', 'diff-equal': l.type==='equal'}">
      <span *ngIf="l.oldLine !== null">({{l.oldLine ?? ''}})</span>
      <span *ngIf="l.newLine !== null">({{l.newLine ?? ''}})</span>
      {{l.text}}
    </div>
  </div>
`
})
export class CompareComponent implements OnInit {
  deviceId!: number;
  c1!: number; c2!: number;
  lines: any[] = [];
  constructor(private route: ActivatedRoute, private cfgs: ConfigsService) { }
  ngOnInit() { this.deviceId = Number(this.route.snapshot.paramMap.get('id')); }
  compare() { this.cfgs.compare(this.c1, this.c2).subscribe((r: any) => this.lines = r); }

  exportDiff() {
    if (!this.lines?.length) return;
    const body = this.lines.map((l: any) => {
      const mark = l.type === 'add' ? '+' : (l.type === 'remove' ? '-' : ' ');
      const a = (l.oldLine ?? '').toString().padStart(4, ' ');
      const b = (l.newLine ?? '').toString().padStart(4, ' ');
      return `${mark} (${a})(${b}) ${l.text}`;
    }).join('\n');
    this.downloadTxt(`diff_${this.c1}_vs_${this.c2}.txt`, body);
  }

  private downloadTxt(filename: string, text: string) {
    const blob = new Blob([text], { type: 'text/plain;charset=utf-8' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = filename;
    a.click();
    URL.revokeObjectURL(a.href);
  }

}
