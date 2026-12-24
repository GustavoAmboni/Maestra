import { maestra } from './maestra/index.js';

document.querySelector('#load').addEventListener('click', async () => {
  const output = document.querySelector('#name');
  try {
    const user = await maestra.play('fetch/user/42');
    output.textContent = user.name;
  } catch (error) {
    output.textContent = `${error.code}: ${error.message}`;
  }
});
