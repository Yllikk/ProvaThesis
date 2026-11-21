import { Component, HostBinding, Input } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Navbar } from '../navbar/navbar';
import { Sidebar } from '../sidebar/sidebar';

@Component({
  selector: 'app-dashboard-layout',
  imports: [RouterOutlet, Navbar, Sidebar],
  templateUrl: './dashboard-layout.html',
  styleUrl: './dashboard-layout.css',
})
export class DashboardLayout {
  @Input() sidebarOpen = false;

  @HostBinding('class.sidebar-open-host')
  get hostOpen(): boolean {
    return this.sidebarOpen;
  }

  setSidebarOpen(open: boolean): void {
    this.sidebarOpen = open;
    document.body.classList.toggle('sidebar-open', open);
  }

  toggleSidebar(): void {
    this.setSidebarOpen(!this.sidebarOpen);
  }
}
