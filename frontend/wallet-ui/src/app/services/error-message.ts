const messages: Record<string, string> = {
  DAILY_LIMIT_EXCEEDED: 'Your daily transfer limit would be exceeded.',
  INSUFFICIENT_BALANCE: 'There is not enough money in this wallet.',
  INVALID_AMOUNT: 'Enter an amount greater than zero with no more than two decimal places.',
  INVALID_CREDENTIALS: 'The username or password is incorrect.',
  REQUEST_ID_CONFLICT: 'This request was already used for a different operation.',
  SELF_TRANSFER: 'Choose a different employee as the recipient.',
  WALLET_FROZEN: 'A frozen wallet cannot send or receive money.'
};

export function errorMessage(error: any): string {
  const code = error?.error?.code;
  return messages[code] || error?.error?.title || error?.message || 'Something went wrong. Please try again.';
}
