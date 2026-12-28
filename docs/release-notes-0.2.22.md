# Agent Usage Monitor 0.2.22

Windows 11 x64向けの改善です。配布物は**未署名**です。
SHA256SUMSで資産の整合性を確認し、Windowsの保護機能を有効なまま使用してください。

## 改善

- **取得が止まったアカウントを知らせます。** 使用量画面の各サービスの上部に、いつから取得できていないか、理由、直し方（例: `gh auth login -h github.com`、`codex login`）を表示します。再ログインなど本人の操作が必要な失敗は約1時間、ネットワークなど一時的な失敗は約24時間続いた時点で1回通知し、次に成功するまで繰り返しません。追加アカウントも対象です。
- **ディスクへの書き込みを大きく減らしました。** 作者のPCの同じ10分間で、0.2.21が189MB、0.2.22が15MBでした（約92%減）。
  - 受領記録は、月全体を書き直す形式から追記する形式に変えました。以前の形式は引き続き読みます。上限（8MB）に近づいて履歴の保存が止まる可能性もなくなります。
  - 日別の履歴は、1回の取得分をまとめて書きます。
  - `state.json`は、アカウントごとではなく巡回ごとに1回保存します。

旧版に戻すと追記形式の受領記録を読まないため、直近分を履歴へ取り込み直します。同じ記録IDのため二重にはなりません。

## 検証と限界

合成データの自動テストと、作者の実データのコピーで、書き込み量、取得、警告の表示を確認しています。
通知の条件は自動テストで確認し、実際の通知の表示は未確認です。
キーボード・スクリーンリーダー操作は未確認です。

## English

- **A stopped account is now announced.** Each service card shows, at the top, since when an account has not been
  fetched, why, and how to fix it (for example `gh auth login -h github.com` or `codex login`). Problems that need you
  (sign-in) are notified once after about an hour; temporary ones such as network errors after about a day, and not again
  until a fetch succeeds. Additional accounts are included.
- **Far fewer disk writes.** Over the same 10 minutes on the author's PC, 0.2.21 wrote 189 MB and 0.2.22 wrote 15 MB.
  Receipts are now appended instead of rewriting a month file per record (the old format is still read, and its 8 MB
  limit no longer applies), daily history is written once per fetch cycle, and `state.json` is saved once per cycle.

Downgrading ignores the appended receipts, so recent records are imported again; identical record IDs prevent duplicates.
Automated tests with synthetic data and a copy of the author's data verify writes, fetching and the card warning. The
notification rules are covered by tests; an actual toast, keyboard and screen-reader operation have not been verified.
Binaries are unsigned; verify SHA256SUMS without disabling Windows protection.
