import hljs from 'highlight.js/lib/core';
import bashLang from 'highlight.js/lib/languages/bash';
import cLang from 'highlight.js/lib/languages/c';
import cppLang from 'highlight.js/lib/languages/cpp';
import csharpLang from 'highlight.js/lib/languages/csharp';
import cssLang from 'highlight.js/lib/languages/css';
import dartLang from 'highlight.js/lib/languages/dart';
import diffLang from 'highlight.js/lib/languages/diff';
import dockerfileLang from 'highlight.js/lib/languages/dockerfile';
import goLang from 'highlight.js/lib/languages/go';
import groovyLang from 'highlight.js/lib/languages/groovy';
import iniLang from 'highlight.js/lib/languages/ini';
import javaLang from 'highlight.js/lib/languages/java';
import javascriptLang from 'highlight.js/lib/languages/javascript';
import jsonLang from 'highlight.js/lib/languages/json';
import kotlinLang from 'highlight.js/lib/languages/kotlin';
import lessLang from 'highlight.js/lib/languages/less';
import luaLang from 'highlight.js/lib/languages/lua';
import markdownLang from 'highlight.js/lib/languages/markdown';
import objectivecLang from 'highlight.js/lib/languages/objectivec';
import perlLang from 'highlight.js/lib/languages/perl';
import phpLang from 'highlight.js/lib/languages/php';
import plaintextLang from 'highlight.js/lib/languages/plaintext';
import psLang from 'highlight.js/lib/languages/powershell';
import pythonLang from 'highlight.js/lib/languages/python';
import rLang from 'highlight.js/lib/languages/r';
import rubyLang from 'highlight.js/lib/languages/ruby';
import rustLang from 'highlight.js/lib/languages/rust';
import scalaLang from 'highlight.js/lib/languages/scala';
import scssLang from 'highlight.js/lib/languages/scss';
import shellLang from 'highlight.js/lib/languages/shell';
import sqlLang from 'highlight.js/lib/languages/sql';
import swiftLang from 'highlight.js/lib/languages/swift';
import typescriptLang from 'highlight.js/lib/languages/typescript';
import xmlLang from 'highlight.js/lib/languages/xml';
import yamlLang from 'highlight.js/lib/languages/yaml';

const selectedLanguages = {
  bash: bashLang,
  c: cLang,
  cpp: cppLang,
  csharp: csharpLang,
  css: cssLang,
  dart: dartLang,
  diff: diffLang,
  dockerfile: dockerfileLang,
  go: goLang,
  groovy: groovyLang,
  ini: iniLang,
  java: javaLang,
  javascript: javascriptLang,
  json: jsonLang,
  kotlin: kotlinLang,
  less: lessLang,
  lua: luaLang,
  markdown: markdownLang,
  objectivec: objectivecLang,
  perl: perlLang,
  php: phpLang,
  plaintext: plaintextLang,
  powershell: psLang,
  python: pythonLang,
  r: rLang,
  ruby: rubyLang,
  rust: rustLang,
  scala: scalaLang,
  scss: scssLang,
  shell: shellLang,
  sql: sqlLang,
  swift: swiftLang,
  typescript: typescriptLang,
  xml: xmlLang,
  yaml: yamlLang,
};

for (const [name, definition] of Object.entries(selectedLanguages)) {
  hljs.registerLanguage(name, definition);
}

export default hljs;
