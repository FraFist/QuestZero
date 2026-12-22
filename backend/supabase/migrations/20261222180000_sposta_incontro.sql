-- Migrazione 28: un incontro con un annuncio si può spostare in un'altra classe dal Calendario.
-- Requisiti: RF-41, RF-42, RF-34 (prova P-18).
--
-- L'annuncio "Nuovo incontro" è legato alla coppia incontro + classe, così non può stare nella
-- bacheca di una classe diversa. Il legame però non seguiva l'incontro: cambiandogli classe il
-- database rifiutava la modifica. Con "on update cascade" l'annuncio si sposta insieme
-- all'incontro. Chi può farlo non cambia: decide la regola class_meetings_update (RF-22).

alter table public.class_posts
  drop constraint class_posts_meeting_same_class,
  add constraint class_posts_meeting_same_class foreign key (meeting_id, class_id)
    references public.class_meetings (id, class_id) on update cascade on delete cascade;
