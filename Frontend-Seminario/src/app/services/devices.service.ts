import { Injectable } from '@angular/core';
import { ApiService } from './api.service';
import { map } from 'rxjs/operators';

export interface Device {
  deviceId: number;
  nombre: string;
  ipAddress: string;
  tipo?: string;
  protocolo: 'Telnet'|'SSH';
  puerto: number;
  activo: boolean;
  fechaRegistro: string;
  hasCred: boolean;
}

@Injectable({ providedIn: 'root' })
export class DevicesService {
  constructor(private api: ApiService) {}

  list(page=1, pageSize=10, q='') {
    return this.api.get<{ total:number; page:number; pageSize:number; items:Device[] }>(
      `/devices`, { page, pageSize, q }
    ).pipe(map((ev:any) => ev?.body ?? ev));
  }

  getById(id: number) {
    return this.api.get<Device>(`/devices/${id}`)
      .pipe(map((ev:any) => (ev?.body ?? ev) as Device));
  }

  create(body: any) {
    return this.api.post<Device>(`/devices`, body)
      .pipe(map((ev:any) => ev?.body ?? ev));
  }

  update(id: number, body: any) {
    return this.api.put<Device>(`/devices/${id}`, body)
      .pipe(map((ev:any) => ev?.body ?? ev));
  }

  disable(id: number) { return this.api.patch(`/devices/${id}/disable`, {})
    .pipe(map((ev:any) => ev?.body ?? ev)); }

  enable(id: number) { return this.api.patch(`/devices/${id}/enable`, {})
    .pipe(map((ev:any) => ev?.body ?? ev)); }
}
