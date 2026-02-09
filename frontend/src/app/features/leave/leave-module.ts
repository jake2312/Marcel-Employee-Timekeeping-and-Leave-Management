import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LeaveRoutingModule } from './leave-routing-module';
import { Leave } from './pages/leave/leave';
import { SharedModule } from '../../shared/shared-module';

@NgModule({
  declarations: [Leave],
  imports: [CommonModule, SharedModule, LeaveRoutingModule]
})
export class LeaveModule {}
