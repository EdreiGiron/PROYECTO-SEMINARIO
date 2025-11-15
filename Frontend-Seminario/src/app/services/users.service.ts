import { Injectable } from '@angular/core';
import { ApiService } from './api.service';
import { map } from 'rxjs/operators';

export interface UserItem {
    userId: number;
    username: string;
    nombreCompleto?: string;
    activo: boolean;
    role: 'Admin' | 'User';
}

export interface PagedUsers {
    total: number;
    page: number;
    pageSize: number;
    items: UserItem[];
}

@Injectable({ providedIn: 'root' })
export class UsersService {
    constructor(private api: ApiService) { }

    list(page = 1, pageSize = 20, q = '') {
        return this.api
            .get<PagedUsers>('/users', { page, pageSize, q })
            .pipe(map((ev: any) => ev?.body ?? ev));
    }

    setRole(id: number, role: 'Admin' | 'User') {
        return this.api
            .put(`/users/${id}/role`, { role })
            .pipe(map((ev: any) => ev?.body ?? ev));
    }

    activate(id: number) {
        return this.api
            .post(`/users/${id}/activate`, {})
            .pipe(map((ev: any) => ev?.body ?? ev));
    }

    deactivate(id: number) {
        return this.api
            .post(`/users/${id}/deactivate`, {})
            .pipe(map((ev: any) => ev?.body ?? ev));
    }
}
