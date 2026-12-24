// src/pages/UserList.tsx
import React from 'react';
import { BiEdit, BiSolidTrash } from 'react-icons/bi';
import { useNavigate } from 'react-router-dom';
import { DataTable } from '../components/DataTable';
import ConfirmDialog from '../features/ui/ConfirmDialog';
import { ToastContainer, useToast } from '../features/ui/Toast';
import { createCrudApi } from '../features/lib/createCrudApi';
import type { User } from '../features/interfaces/user-types';

export default function UserList() {
  const userApi = React.useMemo(() => createCrudApi('Users'), []);
  const [users, setUsers] = React.useState<User[]>([]);
  const [search, setSearch] = React.useState('');
  const [error, setError] = React.useState('');
  const [sortKey, setSortKey] = React.useState<keyof User | undefined>(
    undefined
  );
  const [sortOrder, setSortOrder] = React.useState<'asc' | 'desc'>('asc');
  const [page, setPage] = React.useState(1);
  const [totalPages, setTotalPages] = React.useState(1);
  const navigate = useNavigate();

  // Toast notifications (success / error / warning)
  const { toasts, showToast, removeToast } = useToast();

  // Delete confirmation modal state
  const [deleteTarget, setDeleteTarget] = React.useState<{
    id: number;
    name: string;
  } | null>(null);
  const [deleting, setDeleting] = React.useState(false);

  // Search button / Enter key: reset to page 1 and fetch
  const handleSearch = () => {
    setPage(1);
    fetchUsers(search.trim());
  };

  // Clear button: reset search text and fetch full list
  const handleClear = () => {
    setSearch('');
    setPage(1);
    fetchUsers('');
  };

  // Auto re-fetch only on page / sort change — NOT on typing.
  React.useEffect(() => {
    fetchUsers(search.trim());
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, sortKey, sortOrder]);

  // Load users from the backend
  const fetchUsers = async (searchTerm?: string) => {
    try {
      const term = searchTerm !== undefined ? searchTerm : search.trim();

      // Sort params are sent only when the user has clicked a column header.
      // Otherwise the backend returns its own default order.
      const sortQuery = sortKey
        ? `&sortKey=${encodeURIComponent(String(sortKey))}&sortOrder=${sortOrder}`
        : '';

      const res = await userApi.get<{ users: User[]; total: number }>(
        `GetUsers?search=${encodeURIComponent(term)}&page=${page}&limit=10${sortQuery}`
      );
      setUsers(res.data.users);
      setTotalPages(Math.ceil(res.data.total / 10));
      setError('');
    } catch (err: any) {
      console.error('Failed to load users:', err);
      const backendMessage =
        err?.response?.data?.message ||
        err?.response?.data?.error ||
        (typeof err?.response?.data === 'string' ? err.response.data : null) ||
        'Something went wrong while fetching users.';
      setError(backendMessage);
      setUsers([]);
      // Show warning toast instead of Swal
      showToast('warning', backendMessage);
    }
  };

  // Open the delete confirmation modal
  const askDelete = (id: number, name: string) => {
    setDeleteTarget({ id, name });
  };

  // Close the modal (ignored while the delete request is running)
  const cancelDelete = () => {
    if (!deleting) setDeleteTarget(null);
  };

  // Confirmed: call delete API
  const confirmDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await userApi.post(
        `DeleteUserAccount/${encodeURIComponent(String(deleteTarget.id))}`,
        null
      );
      setDeleteTarget(null);
      showToast('success', 'User deleted successfully.');

      // If the last row of a page was deleted, go to the previous page
      // (the page effect will re-fetch automatically)
      if (users.length === 1 && page > 1) {
        setPage(page - 1);
      } else {
        fetchUsers(search.trim());
      }
    } catch (err: any) {
      console.error('Delete failed:', err);
      const backendMessage =
        err?.response?.data?.message ||
        err?.response?.data?.error ||
        'Delete failed';
      setDeleteTarget(null);
      showToast('error', backendMessage);
    } finally {
      setDeleting(false);
    }
  };

  // Column header click: asc -> desc -> original (backend default) order
  const handleSort = (key: keyof User) => {
    if (sortKey !== key) {
      setSortKey(key);
      setSortOrder('asc');
    } else if (sortOrder === 'asc') {
      setSortOrder('desc');
    } else {
      setSortKey(undefined);
      setSortOrder('asc');
    }

    setPage(1);
  };

  // Capitalize each word (e.g. "super admin" -> "Super Admin")
  const capitalize = (s?: string) =>
    !s
      ? 'N/A'
      : s
          .split(' ')
          .map((w) => w.charAt(0).toUpperCase() + w.slice(1).toLowerCase())
          .join(' ');

  return (
    <>
      <h1 className="text-lg font-semibold text-gray-700 uppercase">
        User List
      </h1>
      <div className="p-4">
        <div className="flex justify-between items-center mb-4 flex-wrap gap-2">
          <div className="flex items-center gap-2">
            <input
              placeholder="Search user..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') handleSearch();
              }}
              className="w-80 border border-gray-300 rounded px-3 py-2 text-sm focus:ring-1 focus:ring-sky-600 focus:outline-none"
            />
            <button
              type="button"
              onClick={handleSearch}
              className="px-4 py-2 text-sm rounded bg-sky-600 text-white hover:bg-sky-700 focus:outline-none"
            >
              Search
            </button>
            {search && (
              <button
                type="button"
                onClick={handleClear}
                className="px-4 py-2 text-sm rounded bg-gray-500 text-white hover:bg-gray-600 focus:outline-none"
                title="Clear Search"
                aria-label="Clear Search"
              >
                Clear
              </button>
            )}
          </div>
        </div>

        <DataTable<User>
          columns={[
            { label: 'First Name', accessor: 'firstName', sortable: true },
            { label: 'Last Name', accessor: 'lastName', sortable: true },
            { label: 'Email', accessor: 'email', sortable: true },
            { label: 'Username', accessor: 'username', sortable: true },
            { label: 'Phone', accessor: 'phone', sortable: true },
            {
              label: 'Role',
              accessor: 'role',
              sortable: true,
              render: (r: User) => capitalize(r.role),
            },
            {
              label: 'Actions',
              accessor: 'actions',
              render: (row: User) => {
                // Permission rules based on the logged-in user's role
                const currentRole = (
                  localStorage.getItem('role') || ''
                ).toLowerCase();
                const currentUserId = Number(localStorage.getItem('userId'));
                const isSuperAdmin = currentRole === 'superadmin';
                const isOwnAccount = currentUserId === row.id;
                const targetRole = (row.role || '').toLowerCase();
                const canEdit =
                  isSuperAdmin ||
                  isOwnAccount ||
                  (currentRole === 'manager' && targetRole === 'engineer');
                const canDelete = isSuperAdmin;
                return (
                  <div className="flex justify-center gap-1">
                    {/* Edit opens a separate page, so no edit modal is needed */}
                    <button
                      onClick={() => navigate(`/manage-user/${row.id}`)}
                      disabled={!canEdit}
                      className="text-sky-600 hover:text-sky-700 disabled:text-gray-400 disabled:cursor-not-allowed"
                      title={
                        canEdit
                          ? 'Edit user'
                          : currentRole === 'manager'
                            ? 'Manager can edit own account and engineers only'
                            : 'You can only edit your own account (unless you are SuperAdmin)'
                      }
                    >
                      <BiEdit className="text-xl me-2" />
                    </button>
                    {/* Delete opens the confirmation modal */}
                    <button
                      onClick={() => askDelete(row.id, row.firstName)}
                      disabled={!canDelete}
                      className="text-red-500 hover:text-red-700 disabled:text-gray-400 disabled:cursor-not-allowed"
                      title={
                        canDelete
                          ? 'Delete user'
                          : 'Only SuperAdmin can delete users'
                      }
                    >
                      <BiSolidTrash className="text-xl" />
                    </button>
                  </div>
                );
              },
            },
          ]}
          paginatedData={users ?? []}
          search={search}
          setSearch={setSearch}
          sortKey={sortKey}
          sortOrder={sortOrder}
          handleSort={handleSort}
          page={page}
          setPage={setPage}
          totalPages={totalPages}
        />
      </div>

      {/* Delete confirmation modal */}
      <ConfirmDialog
        open={!!deleteTarget}
        title="Delete User?"
        message={
          <>
            Are you sure you want to delete{' '}
            <strong className="text-gray-700">{deleteTarget?.name}</strong>?
            This action cannot be undone.
          </>
        }
        confirmText="Delete"
        cancelText="Cancel"
        loading={deleting}
        onConfirm={confirmDelete}
        onCancel={cancelDelete}
      />

      {/* Top-right toast notifications */}
      <ToastContainer toasts={toasts} onClose={removeToast} />
    </>
  );
}
