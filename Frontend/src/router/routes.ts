import LandingView from '@/views/landing/Landing.vue'
import Dashboard    from '@/views/dashboard/Dashboard.vue'
import Expenses     from '@/views/expenses/Expenses.vue'
import Incomes      from '@/views/incomes/Incomes.vue'
import Categories   from '@/views/categories/Categories.vue'
import Accounts     from '@/views/accounts/Accounts.vue'
import Budget       from '@/views/budget/Budget.vue'
import Goals        from '@/views/goals/Goals.vue'
import Simulator    from '@/views/simulator/Simulator.vue'
import Debts        from '@/views/debts/Debts.vue'
import Installments from '@/views/installments/Installments.vue'
import Projection   from '@/views/projection/Projection.vue'
import History      from '@/views/history/History.vue'
import Profile      from '@/views/users/Profile.vue'
import Login        from '@/views/users/Login.vue'
import Register     from '@/views/users/Register.vue'
import ForgotPassword from '@/views/users/ForgotPassword.vue'
import ResetPassword  from '@/views/users/ResetPassword.vue'

const auth = { requiresAuth: true }

const routes = [
  { path: '/', component: LandingView, meta: { guest: true } },

  { path: '/dashboard',   component: Dashboard,   meta: auth },
  { path: '/gastos',      component: Expenses,    meta: auth },
  { path: '/ingresos',    component: Incomes,     meta: auth },
  { path: '/categorias',  component: Categories,  meta: auth },
  { path: '/presupuesto', component: Budget,      meta: auth },
  { path: '/metas',       component: Goals,       meta: auth },
  { path: '/deudas',      component: Debts,       meta: auth },
  { path: '/cuotas',      component: Installments, meta: auth },
  { path: '/cuentas',     component: Accounts,    meta: auth },
  { path: '/simulador',   component: Simulator,   meta: auth },
  { path: '/proyeccion',  component: Projection,  meta: auth },
  { path: '/historial',   component: History,     meta: auth },
  { path: '/perfil',      component: Profile,     meta: auth },

  { path: '/login',    component: Login,    meta: { guest: true } },
  { path: '/register', component: Register, meta: { guest: true } },
  { path: '/forgot-password', component: ForgotPassword, meta: { guest: true } },
  { path: '/reset-password',  component: ResetPassword,  meta: { guest: true } },
]

export default routes
