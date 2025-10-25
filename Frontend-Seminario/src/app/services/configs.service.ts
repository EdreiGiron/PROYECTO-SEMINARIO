import { Injectable } from '@angular/core';
import { ApiService } from './api.service';

export interface ConfigItem { configId:number; fechaCaptura:string; hashSha256:string; }
@Injectable({ providedIn: 'root' })
export class ConfigsService {
  constructor(private api: ApiService){}
  capture(deviceId:number){ return this.api.post(`/devices/${deviceId}/configs`, {}); }
  import(deviceId:number, contenido:string){ return this.api.post(`/devices/${deviceId}/configs/import`, { contenido }); }
  list(deviceId:number, page=1, pageSize=10){ return this.api.get<{total:number,page:number,pageSize:number,items:ConfigItem[]}>(`/devices/${deviceId}/configs`, { page, pageSize }); }
  get(deviceId:number, configId:number){ return this.api.get(`/devices/${deviceId}/configs/${configId}`); }
  baseline(configId:number){ return this.api.get(`/configs/${configId}/baseline-check`); }
  compare(c1:number, c2:number){ return this.api.post(`/compare`, { config1Id: c1, config2Id: c2 }); }
}
