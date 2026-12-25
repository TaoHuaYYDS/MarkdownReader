# 根目录之外的文件（负向测试专用）

本文件位于 `src/tests/fixtures/` 下，而不是验收根目录 `src/tests/fixtures/markdown/` 内。
若在阅读器打开 `src/tests/fixtures/markdown` 作为根目录时点击 `full-feature.md` 中的“越界打开 outside-note.md”，应当被拦截并弹出通知条，绝不在阅读器中打开本文件。
